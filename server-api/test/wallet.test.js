import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { makeCtx } from './helpers.js';

let c;
beforeAll(async () => { c = await makeCtx(); });
afterAll(() => c.close());

const userId = async (o) => (await c.db.collection('characters').findOne({ nameLower: o.char.name.toLowerCase() })).userId;
const ledgerOf = (uid) => c.db.collection('gem_ledger').find({ userId: uid }).sort({ at: 1 }).toArray();

describe('wallet grant + ledger', () => {
  it('a grant adds gems and writes one ledger row', async () => {
    const o = await c.online();
    const uid = await userId(o);
    const r = await c.app.wallet.credit(uid, { free: 500 }, { opId: 'g1-' + uid, actor: 'cli', reason: 'test' });
    expect(r).toMatchObject({ wallet: { paid: 0, free: 500 }, replayed: false });
    const rows = await ledgerOf(uid);
    expect(rows).toHaveLength(1);
    expect(rows[0]).toMatchObject({ kind: 'grant', free: 500, paid: 0, after: { paid: 0, free: 500 }, actor: 'cli' });
  });

  it('the same opId never counts twice', async () => {
    const o = await c.online();
    const uid = await userId(o);
    await c.app.wallet.credit(uid, { paid: 100 }, { opId: 'dup-' + uid, actor: 'cli' });
    const again = await c.app.wallet.credit(uid, { paid: 100 }, { opId: 'dup-' + uid, actor: 'cli' });
    expect(again).toMatchObject({ replayed: true, wallet: { paid: 100, free: 0 } });
    expect(await ledgerOf(uid)).toHaveLength(1);
  });

  it('parallel grants with one opId add once', async () => {
    const o = await c.online();
    const uid = await userId(o);
    const rs = await Promise.all([1, 2, 3, 4].map(() => c.app.wallet.credit(uid, { free: 50 }, { opId: 'race-' + uid, actor: 'cli' })));
    expect(rs.every((r) => r.wallet.free === 50)).toBe(true);
    expect(await ledgerOf(uid)).toHaveLength(1);
  });

  it('redeem and account/get report the wallet; account/write leaves it alone', async () => {
    const o = await c.online();
    expect(o.account.wallet).toEqual({ paid: 0, free: 0 });
    await c.app.wallet.credit(await userId(o), { free: 7, paid: 3 }, { opId: 'vis-' + o.char.id, actor: 'cli' });
    const g = await c.svc('POST', `/internal/characters/${o.char.id}/account/get`, { sessionId: o.sessionId });
    expect(g.body.wallet).toEqual({ paid: 3, free: 7 });
    const w = await c.svc('POST', `/internal/characters/${o.char.id}/account/write`, { sessionId: o.sessionId, rev: g.body.rev, reqId: 'req-wal-keep', state: { ...g.body.state, tickets: 4 } });
    expect(w.status).toBe(200);
    expect(w.body.wallet).toEqual({ paid: 3, free: 7 });
    // a zone that smuggles a wallet into the state: stripped, balance unchanged
    const sneaky = await c.svc('POST', `/internal/characters/${o.char.id}/account/write`, { sessionId: o.sessionId, rev: w.body.rev, reqId: 'req-wal-sneak', state: { ...g.body.state, tickets: 4, wallet: { free: 99999 } } });
    expect(sneaky.body.wallet).toEqual({ paid: 3, free: 7 });
  });

  it('a negative grant is refused', async () => {
    const o = await c.online();
    await expect(c.app.wallet.credit(await userId(o), { free: -5 }, { opId: 'neg-' + o.char.id, actor: 'cli' })).rejects.toMatchObject({ code: 'bad_amount' });
  });
});
