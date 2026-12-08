import { ApiError, parse } from '../errors.js';
import { applyOps } from '../rpg/inventory-ops.js';
import { attemptEnhance, findDurabilityTamper, findEnhanceTamper } from '../rpg/enhance-logic.js';
import { keepWantedDay } from '../rpg/wanted-day.js';
import { accountGetSchema, gemShopBuySchema, accountWriteSchema, endSessionSchema, enhanceSchema, opsRequestSchema, redeemSchema, saveSchema, tradeCommitSchema, wagerEscrowSchema, wagerMatchParamsSchema, wagerSettleSchema } from '../schemas.js';

/** Zone-server routes, guarded by the shared service key (x-service-key). Every write needs the session lock + the current rev. */
export function internalRoutes(app, { cfg, characters, accounts, tickets, guards, rand, wagers, wallet }) {
  const opts = { preHandler: guards.requireService };
  const noEnhanceTamper = (oldState, newState) => {
    const uid = findEnhanceTamper(oldState, newState);
    if (uid) throw new ApiError(422, 'enhance_tamper', `Item ${uid} carries an enhance level the API never granted`);
    const pet = findDurabilityTamper(oldState, newState);
    if (pet) throw new ApiError(422, 'durability_tamper', `Pet ${pet} carries more durability than the API has stored`);
  };
  // Guard for save and trade: reject tampering, then keep the Wanted Boss claim day from going backwards.
  const stateGuard = (oldState, newState) => { noEnhanceTamper(oldState, newState); keepWantedDay(oldState, newState); };

  // Consumes the ticket, takes the one-session lock and returns the character + account (created with defaults on first login) to load.
  app.post('/internal/tickets/redeem', opts, async (req) => {
    const { ticket } = parse(redeemSchema, req.body);
    const { characterId } = await tickets.redeem(ticket);
    // A card wager whose hold ran out (zone crash) gives the card back BEFORE the lock, so the state loaded below already has it. Never blocks the login.
    await wagers.refundExpiredFor(characterId).catch((e) => req.log.error({ err: e, characterId }, 'card wager refund failed'));
    const { sessionId, doc } = await characters.lockSession(characterId, cfg.ZONE_ID);
    const account = await accounts.getOrCreate(doc.userId);
    return { sessionId, userId: String(doc.userId), character: characters.full(doc), account: { rev: account.rev, state: account.state, wallet: accounts.walletOf(account) } };
  });

  // Periodic / event snapshot (level-up, rare drop, zone change, logout). Returns the new rev.
  app.post('/internal/characters/:id/save', opts, async (req) => {
    const { sessionId, rev, state } = parse(saveSchema, req.body);
    return characters.save(req.params.id, sessionId, rev, state, stateGuard);
  });

  // One trade: both characters change together or not at all. Retrying a tradeId is safe.
  app.post('/internal/trades/commit', opts, async (req) => {
    const { tradeId, a, b } = parse(tradeCommitSchema, req.body);
    return characters.commitTrade(tradeId, a, b, stateGuard);
  });

  // Card Wager v2 escrow: the whole 8-card deck of both characters leaves them before the duel. Retrying a matchId is safe. 403 wager_disabled when switched off.
  app.post('/internal/card-wagers/escrow', opts, async (req) => {
    const { matchId, a, b } = parse(wagerEscrowSchema, req.body);
    return wagers.escrow(matchId, a, b, stateGuard);
  });

  // End of a duel: the winner takes ONE picked card of the loser deck, a draw gives everything back. Idempotent per matchId (also works with the switch off).
  app.post('/internal/card-wagers/:matchId/settle', opts, async (req) => {
    const { matchId } = parse(wagerMatchParamsSchema, req.params);
    const { result, pick, a, b } = parse(wagerSettleSchema, req.body);
    return wagers.settle(matchId, result, pick, { a, b }, stateGuard);
  });

  // Atomic batch of inventory / equipment / currency changes (e.g. rare drop pickup, potion purchase).
  app.post('/internal/characters/:id/ops', opts, async (req) => {
    const { sessionId, rev, reqId, ops } = parse(opsRequestSchema, req.body);
    return characters.mutate(req.params.id, sessionId, rev, reqId, 'ops', (state) => {
      const next = applyOps(state, ops);
      return { changed: true, state: next, result: { ok: true }, before: { ops }, after: null };
    });
  });

  // One enhance attempt, rolled here with the C# numbers; costs 1 Upgrade Stone (also on failure). Idempotent per reqId.
  app.post('/internal/characters/:id/enhance', opts, async (req) => {
    const { sessionId, rev, reqId, itemUid } = parse(enhanceSchema, req.body);
    return characters.mutate(req.params.id, sessionId, rev, reqId, 'enhance', (state) => {
      const r = attemptEnhance(state, itemUid, rand);
      const result = { ok: r.ok, success: r.success, level: r.level, reason: r.reason, itemUid, upgradeStone: r.state.upgradeStone };
      return { changed: r.ok, state: r.state, result, before: { upgradeStone: state.upgradeStone }, after: { level: r.level, upgradeStone: r.state.upgradeStone } };
    });
  });

  // Account snapshot (gacha pets, pity, daily/weekly rewards) of the character's owner. Needs the session lock.
  app.post('/internal/characters/:id/account/get', opts, async (req) => {
    const { sessionId } = parse(accountGetSchema, req.body);
    const { account } = await accounts.getForCharacterSession(req.params.id, sessionId);
    return { rev: account.rev, state: account.state, wallet: accounts.walletOf(account) };
  });

  // Star Gem shop: buys one mount for the account. Price from the server catalog only; free gems first; mount + wallet + ledger in one transaction. Idempotent per reqId.
  app.post('/internal/characters/:id/gem-shop/buy', opts, async (req) => {
    const { sessionId, reqId, sku } = parse(gemShopBuySchema, req.body);
    return wallet.buyMount(req.params.id, sessionId, reqId, sku);
  });

  // Writes the whole account snapshot. Idempotent per reqId, rev-checked, rejects any rollback (account_tamper).
  app.post('/internal/characters/:id/account/write', opts, async (req) => {
    const { sessionId, rev, reqId, state } = parse(accountWriteSchema, req.body);
    return accounts.write(req.params.id, sessionId, rev, reqId, state);
  });

  // Releases the lock (call after the final save). Idempotent.
  app.post('/internal/sessions/:sessionId/end', opts, async (req) => {
    const { characterId } = parse(endSessionSchema, req.body);
    return { released: await characters.endSession(characterId, req.params.sessionId) };
  });

  // A zone process just started: nobody can be online on it any more, whatever the locks say.
  app.post('/internal/zones/:zoneId/reset-sessions', opts, async (req) => {
    if (req.params.zoneId !== cfg.ZONE_ID) throw new ApiError(404, 'not_found', 'No such zone');
    const released = await characters.releaseZoneSessions(cfg.ZONE_ID);
    // Its duels are gone with it: held card wagers go back to their owners (the locks above are free now).
    const refunded = await wagers.refundZone(cfg.ZONE_ID).catch((e) => { req.log.error({ err: e }, 'card wager zone refund failed'); return 0; });
    return { released, refunded };
  });

  // Zone registry stub (phase 4 fills it).
  app.get('/internal/zones', opts, async () => ({ zones: [{ id: cfg.ZONE_ID, host: cfg.ZONE_HOST, port: cfg.ZONE_PORT }] }));
}
