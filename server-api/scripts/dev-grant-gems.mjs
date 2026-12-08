// DEV / STAGING ONLY: grants Star Gem to the account of a user straight in the database (there is no real payment yet). Writes a gem_ledger row (actor "cli").
//   node scripts/dev-grant-gems.mjs --uri <mongo uri> --db <name> --user <username> --amount N [--type free|paid] [--reason text] [--op <opId>]
// Same --op twice grants once. Refuses anything but a loopback database. The player sees the new balance after the next account change or a relog.
import crypto from 'node:crypto';
import { MongoClient } from 'mongodb';

const arg = (k) => { const i = process.argv.indexOf(k); return i >= 0 ? process.argv[i + 1] : undefined; };
const uri = arg('--uri');
if (!/^mongodb:\/\/(127\.0\.0\.1|localhost)[:/]/.test(uri ?? '') || !['127.0.0.1', 'localhost'].includes(new URL(uri).hostname)) throw new Error('dev-grant-gems only runs against a loopback database');
const amount = Number(arg('--amount'));
if (!Number.isInteger(amount) || amount < 1 || amount > 1_000_000) throw new Error('--amount must be an integer from 1 to 1000000');
const type = arg('--type') ?? 'free';
if (type !== 'free' && type !== 'paid') throw new Error('--type is free or paid');
const opId = `grant:cli:${arg('--op') ?? crypto.randomUUID()}`;
const client = await new MongoClient(uri).connect();
try {
  const db = client.db(arg('--db'));
  const user = await db.collection('users').findOne({ usernameLower: String(arg('--user')).toLowerCase() });
  if (!user) throw new Error(`no user ${arg('--user')}`);
  const userId = String(user._id); // accounts / characters key users by the STRING id (the JWT subject), not the ObjectId
  const accounts = db.collection('accounts'), ledger = db.collection('gem_ledger');
  await db.collection('gem_ledger').createIndex({ opId: 1 }, { unique: true });
  await accounts.updateOne({ _id: userId }, { $setOnInsert: { rev: 0, state: {}, recentOps: [], createdAt: new Date() } }, { upsert: true });
  const out = await client.withSession((s) => s.withTransaction(async () => {
    const prior = await ledger.findOne({ opId }, { session: s });
    if (prior) return { after: prior.after, replayed: true };
    const r = await accounts.findOneAndUpdate({ _id: userId }, { $inc: { [`wallet.${type}`]: amount } }, { returnDocument: 'after', session: s });
    const after = { paid: 0, free: 0, ...r.wallet };
    await ledger.insertOne({ opId, userId, kind: 'grant', paid: type === 'paid' ? amount : 0, free: type === 'free' ? amount : 0, after, actor: 'cli', reason: arg('--reason') ?? 'dev grant', at: new Date() }, { session: s });
    return { after, replayed: false };
  }));
  console.log(JSON.stringify({ user: user.usernameLower, ...out }));
} finally {
  await client.close();
}
