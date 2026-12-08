import { z } from 'zod';
import { APPEARANCE_HAIR_COLORS, APPEARANCE_OUTFIT_COLORS, CARD_IDS, CLASS_IDS, MAX_INT } from './rpg/rpg-constants.js';
import { opsSchema } from './rpg/inventory-ops.js';
import { stateSchema } from './rpg/item-validation.js';
import { accountStateSchema } from './rpg/account-validation.js';

// bcrypt only hashes the first 72 BYTES, so cap by bytes (not chars) to avoid silently truncated passwords.
const password = z
  .string()
  .min(8, 'at least 8 characters')
  .refine((p) => Buffer.byteLength(p, 'utf8') <= 72, 'at most 72 bytes');

export const registerSchema = z.object({
  username: z.string().trim().min(3).max(20).regex(/^[A-Za-z0-9_]+$/, 'letters, digits and _ only'),
  email: z.string().trim().toLowerCase().email().max(254),
  password,
});

export const loginSchema = z.object({
  login: z.string().trim().min(1).max(254), // username or email
  password: z.string().min(1).max(200),
});

export const refreshSchema = z.object({ refreshToken: z.string().min(20).max(200) });
export const resetRequestSchema = z.object({ email: z.string().trim().toLowerCase().email().max(254) });
export const resetConfirmSchema = z.object({ token: z.string().min(20).max(200), password });

// The look picked on the creation screen (CharacterAppearanceData.ForNewCharacter): both colours chosen, no hat (hats drop / are bought later).
// Optional: an older client sends name + class only and the character keeps the name-hash default look.
export const createAppearanceSchema = z.object({
  hairStyle: z.number().int().min(0).max(255).default(0),
  hairColorIndex: z.number().int().min(0).max(APPEARANCE_HAIR_COLORS - 1),
  outfitColorIndex: z.number().int().min(0).max(APPEARANCE_OUTFIT_COLORS - 1),
  // 29/11 Paper Doll V3: the face set (eyes + brows + mouth) and eye colour (-1 = the face's own iris) of a class with face layers.
  faceStyle: z.number().int().min(0).max(255).default(0),
  eyeColorIndex: z.number().int().min(-1).max(254).default(-1),
}).strict();

export const createCharacterSchema = z.object({
  name: z.string().trim().min(3).max(16).regex(/^[A-Za-z0-9_]+$/, 'letters, digits and _ only'),
  classId: z.enum(CLASS_IDS),
  appearance: createAppearanceSchema.optional(),
  slot: z.number().int().min(0).max(63).optional(), // the empty slot the player picked on the character select screen; absent = the first free one
});

const sessionId = z.string().regex(/^[a-f0-9]{32}$/);
const reqId = z.string().min(8).max(64).regex(/^[A-Za-z0-9._-]+$/);
const rev = z.number().int().min(0);

export const redeemSchema = z.object({ ticket: z.string().min(20).max(200) });
export const saveSchema = z.object({ sessionId, rev, state: stateSchema });
export const opsRequestSchema = z.object({ sessionId, rev, reqId, ops: opsSchema });
export const enhanceSchema = z.object({ sessionId, rev, reqId, itemUid: z.string().min(1).max(64) });
const tradeSide = z.object({
  characterId: z.string().length(24), sessionId, rev, state: stateSchema,
  giveUids: z.array(z.string().min(1).max(64)).max(6), // TradeBook.MaxItems
  giveGold: z.number().int().min(0).max(MAX_INT),
});
export const tradeCommitSchema = z.object({ tradeId: reqId, a: tradeSide, b: tradeSide });
const wagerSide = z.object({ characterId: z.string().length(24), sessionId, rev, state: stateSchema }); // state.cardDeck = the 8 staked cards
export const wagerEscrowSchema = z.object({ matchId: reqId, a: wagerSide, b: wagerSide });
const wagerReceiver = z.object({ sessionId, rev, state: stateSchema }); // a receiver that is online on the zone
export const wagerSettleSchema = z.object({ result: z.enum(['a', 'b', 'draw']), pick: z.enum(CARD_IDS).optional(), a: wagerReceiver.optional(), b: wagerReceiver.optional() }); // pick = the card the winner takes from the loser deck
export const wagerMatchParamsSchema = z.object({ matchId: reqId });
export const endSessionSchema = z.object({ characterId: z.string().length(24) });

export const accountGetSchema = z.object({ sessionId });
export const accountWriteSchema = z.object({ sessionId, rev, reqId, state: accountStateSchema });
export const gemShopBuySchema = z.object({ sessionId, reqId, sku: z.string().min(1).max(40).regex(/^[a-z0-9._-]+$/) });
