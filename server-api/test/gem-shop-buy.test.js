import { afterAll, beforeAll, describe, expect, it } from 'vitest';
import { makeCtx } from './helpers.js';
import { findAccountTamper, newAccountState } from '../src/rpg/account-validation.js';

let c;
beforeAll(async () => { c = await makeCtx(); });
afterAll(() => c.close());

const uidOf = async (o) => (await c.db.collection('characters').findOne({ nameLower: o.char.name.toLowerCase() })).userId;
const grant = async (o, w, op) => c.app.wallet.credit(await uidOf(o), w, { opId: `${op}-${o.char.id}`, actor: 'cli' });
const buy = (o, sku, reqId) => c.svc('POST', `/internal/characters/${o.char.id}/gem-shop/buy`, { sessionId: o.sessionId, reqId, sku });
const accGet = (o) => c.svc('POST', `/internal/characters/${o.char.id}/account/get`, { sessionId: o.sessionId });

describe('gem-shop/buy', () => {
  it('enough gems: mount owned, rev + 1, free gems spent before paid, one spend ledger row', async () => {
    const o = await c.online();
    await grant(o, { free: 400, paid: 1000 }, 'a');
    const r = await buy(o, 'mount.leon', 'req-buy-leon-1');
    expect(r.status).toBe(200);
    expect(r.body).toMatchObject({ rev: 1, replayed: false, wallet: { free: 0, paid: 410 } });
    expect(r.body.state.mounts).toEqual(['leon']);
    const rows = await c.db.collection('gem_ledger').find({ userId: await uidOf(o), kind: 'spend' }).toArray();
    expect(rows).toHaveLength(1);
    expect(rows[0]).toMatchObject({ free: -400, paid: -590, sku: 'mount.leon', after: { free: 0, paid: 410 } });
    const g = await accGet(o);
    expect(g.body).toMatchObject({ rev: 1, wallet: { free: 0, paid: 410 } });
    expect(g.body.state.mounts).toEqual(['leon']);
  });

  it('not enough gems: refused, nothing changes', async () => {
    const o = await c.online();
    await grant(o, { free: 989 }, 'a');
    const r = await buy(o, 'mount.drake', 'req-buy-short-1');
    expect(r.status).toBe(422);
    expect(r.body.error.code).toBe('insufficient_gems');
    const g = await accGet(o);
    expect(g.body).toMatchObject({ rev: 0, wallet: { free: 989, paid: 0 } });
    expect(g.body.state.mounts).toEqual([]);
  });

  it('owning it already is refused and charges nothing; unknown sku too', async () => {
    const o = await c.online();
    await grant(o, { free: 3000 }, 'a');
    expect((await buy(o, 'mount.kirin', 'req-buy-own-1')).status).toBe(200);
    const again = await buy(o, 'mount.kirin', 'req-buy-own-2');
    expect(again.status).toBe(422);
    expect(again.body.error.code).toBe('already_owned');
    expect((await buy(o, 'mount.dragon', 'req-buy-own-3')).body.error.code).toBe('unknown_sku');
    expect((await accGet(o)).body.wallet).toEqual({ paid: 0, free: 3000 - 990 });
  });

  it('a repeated reqId returns the first result and charges once', async () => {
    const o = await c.online();
    await grant(o, { free: 3000 }, 'a');
    await buy(o, 'mount.frostfang', 'req-buy-same-1');
    const replay = await buy(o, 'mount.frostfang', 'req-buy-same-1');
    expect(replay.status).toBe(200);
    expect(replay.body).toMatchObject({ replayed: true, rev: 1, wallet: { free: 2010 } });
    expect(await c.db.collection('gem_ledger').countDocuments({ userId: await uidOf(o), kind: 'spend' })).toBe(1);
  });

  it('parallel buys never push the wallet below zero', async () => {
    const o = await c.online();
    await grant(o, { free: 1500 }, 'a'); // one mount only
    const rs = await Promise.all(['mount.leon', 'mount.drake', 'mount.kirin'].map((sku, i) => buy(o, sku, `req-buy-par-${i}`)));
    expect(rs.filter((r) => r.status === 200)).toHaveLength(1);
    const g = await accGet(o);
    expect(g.body.wallet).toEqual({ paid: 0, free: 510 });
    expect(g.body.state.mounts).toHaveLength(1);
  });

  it('a hero without the session lock cannot buy', async () => {
    const o = await c.online();
    await grant(o, { free: 990 }, 'a');
    const r = await c.svc('POST', `/internal/characters/${o.char.id}/gem-shop/buy`, { sessionId: 'f'.repeat(32), reqId: 'req-buy-nolock', sku: 'mount.leon' });
    expect(r.status).toBe(409);
  });

  it('account/write cannot add a premium mount or drop an owned one, but may add a gold mount', async () => {
    const o = await c.online();
    const state = (await accGet(o)).body.state;
    const w = (st, rev, reqId) => c.svc('POST', `/internal/characters/${o.char.id}/account/write`, { sessionId: o.sessionId, rev, reqId, state: st });
    expect((await w({ ...state, mounts: ['leon'] }, 0, 'req-mnt-add-1')).status).toBe(422);
    const ok = await w({ ...state, mounts: ['galebeak'] }, 0, 'req-mnt-add-2');
    expect(ok.status).toBe(200);
    const drop = await w({ ...state, mounts: [] }, ok.body.rev, 'req-mnt-add-3');
    expect(drop.status).toBe(422);
    expect(drop.body.error.code).toBe('account_tamper');
  });

  it('the tamper check is pure: premium added / mount missing', () => {
    const a = newAccountState();
    expect(findAccountTamper(a, { ...a, mounts: ['kirin'] })).toMatch(/premium mount kirin/);
    expect(findAccountTamper({ ...a, mounts: ['stag'] }, a)).toMatch(/mount stag is missing/);
    expect(findAccountTamper(a, { ...a, mounts: ['stag'] })).toBeNull();
  });
});

describe('character mountPick', () => {
  it('the character state keeps a mount pick and falls back to the boar for an unknown one', async () => {
    const { newCharacterState, stateSchema } = await import('../src/rpg/item-validation.js');
    const base = newCharacterState('warrior');
    expect(stateSchema.parse(base).mountPick).toBe('');
    expect(stateSchema.parse({ ...base, mountPick: 'kirin' }).mountPick).toBe('kirin');
    expect(stateSchema.parse({ ...base, mountPick: 'unicorn' }).mountPick).toBe('');
  });
});
