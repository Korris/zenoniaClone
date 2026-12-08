import { ApiError, conflict } from '../errors.js';
import { GEM_CATALOG } from '../rpg/mount-ids.js';
import { walletOf } from './account-service.js';

const RECENT_OPS = 30; // idempotency window per account (same as account-service)

/**
 * Star Gem wallet (phase 00 of plans/261206-1545-star-gem-premium-currency-mount-shop). The balance lives in `accounts.wallet {paid, free}`, OUTSIDE `state`,
 * so the zone's whole-state account writes can never touch or roll it back. Only this service changes it, and only inside one MongoDB transaction that also
 * appends a row to `gem_ledger` (append-only: no API updates or deletes it; unique `opId` = the same operation never counts twice).
 * Ledger row: { opId, userId, kind: grant|purchase|spend|refund|adjust, paid, free (deltas), after {paid, free}, sku?, platform?, orderId?, actor, reason?, at }.
 */
export function createWalletService({ db, now, accounts, characters }) {
  const col = db.collection('accounts');
  const ledger = db.collection('gem_ledger');
  const rev409 = (currentRev) => conflict('rev_conflict', 'Account changed since the given rev', { currentRev });

  const run = (fn) => db.client.withSession((session) => session.withTransaction(() => fn(session)));
  const wrapDup = async (fn) => {
    try { return await fn(); } catch (e) { if (e?.code === 11000) return null; throw e; } // lost a race on a unique opId: the other attempt did the work
  };

  /**
   * Adds Star Gem (delta >= 0 each) to userId's wallet. kind: 'grant' (admin / dev / event, usually free), 'purchase' (paid, from a store receipt), 'refund' / 'adjust' may pass negatives
   * (the wallet may then go below 0 so a refunded purchase already spent is paid back by future gems; spending needs >= price, so it blocks until it is positive again).
   * Replaying an opId returns the first result and changes nothing.
   */
  async function credit(userId, { paid = 0, free = 0 }, { opId, kind = 'grant', actor, reason, sku, platform, orderId }) {
    if (!opId || !actor) throw new ApiError(400, 'bad_op', 'opId and actor are required');
    if (!Number.isInteger(paid) || !Number.isInteger(free)) throw new ApiError(400, 'bad_amount', 'amounts are integers');
    if ((kind === 'grant' || kind === 'purchase') && (paid < 0 || free < 0)) throw new ApiError(400, 'bad_amount', 'a grant cannot be negative');
    await accounts.getOrCreate(userId); // the document must exist before the transaction
    const out = await wrapDup(() => run(async (session) => {
      const prior = await ledger.findOne({ opId }, { session });
      if (prior) return { wallet: prior.after, replayed: true };
      const r = await col.findOneAndUpdate({ _id: userId }, { $inc: { 'wallet.paid': paid, 'wallet.free': free } }, { returnDocument: 'after', session });
      const wallet = walletOf(r);
      await ledger.insertOne({ opId, userId, kind, paid, free, after: wallet, sku, platform, orderId, actor, reason, at: new Date(now()) }, { session });
      return { wallet, replayed: false };
    }));
    if (out) return out;
    const prior = await ledger.findOne({ opId });
    return { wallet: prior.after, replayed: true };
  }

  /**
   * Buys a catalog SKU for the account of `characterId` (session lock enforced): checks the price from the catalog (never from the client), takes free gems first,
   * then paid ones, adds the mount to account.state.mounts and bumps rev, all in one transaction with one ledger row. Idempotent per reqId.
   * Returns { rev, state, wallet, replayed }.
   */
  async function buyMount(characterId, sessionId, reqId, sku) {
    const entry = GEM_CATALOG.find((e) => e.sku === sku);
    if (!entry) throw new ApiError(422, 'unknown_sku', 'No such item in the Star Gem shop');
    const char = await characters.getForSession(characterId, sessionId);
    const userId = char.userId;
    await accounts.getOrCreate(userId);
    const opId = `spend:${userId}:${reqId}`;
    const out = await wrapDup(() => run(async (session) => {
      const doc = await col.findOne({ _id: userId }, { session });
      const state = accounts.normalizeState(doc.state);
      if (doc.recentOps?.some((o) => o.reqId === reqId) || await ledger.findOne({ opId }, { session })) return { rev: doc.rev, state, wallet: walletOf(doc), replayed: true };
      if (state.mounts.includes(entry.mountId)) throw new ApiError(422, 'already_owned', 'You already own this mount');
      const w = walletOf(doc);
      if (w.paid + w.free < entry.price) throw new ApiError(422, 'insufficient_gems', 'Not enough Star Gem', { price: entry.price, free: w.free, paid: w.paid });
      const fromFree = Math.min(Math.max(w.free, 0), entry.price);
      const fromPaid = entry.price - fromFree; // free first (user decision 06/12)
      const wallet = { free: w.free - fromFree, paid: w.paid - fromPaid };
      const next = { ...state, mounts: [...state.mounts, entry.mountId] };
      const r = await col.findOneAndUpdate(
        { _id: userId, rev: doc.rev },
        { $set: { state: next, wallet }, $inc: { rev: 1 }, $push: { recentOps: { $each: [{ reqId, rev: doc.rev + 1 }], $slice: -RECENT_OPS } } },
        { returnDocument: 'after', session },
      );
      if (!r) throw rev409(doc.rev);
      await ledger.insertOne({ opId, userId, kind: 'spend', paid: -fromPaid, free: -fromFree, after: wallet, sku, actor: `char:${characterId}`, at: new Date(now()) }, { session });
      return { rev: r.rev, state: next, wallet, replayed: false };
    }));
    if (out) return out;
    const doc = await col.findOne({ _id: userId }); // a parallel attempt with the same reqId won
    return { rev: doc.rev, state: accounts.normalizeState(doc.state), wallet: walletOf(doc), replayed: true };
  }

  return { credit, buyMount };
}
