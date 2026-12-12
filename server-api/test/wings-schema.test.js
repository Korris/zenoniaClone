import { describe, expect, it } from 'vitest';
import { newCharacterState, stateSchema } from '../src/rpg/item-validation.js';
import { requiredEquipLevel, SLOTS, WINGS_COUNT, WINGS_KEYS, WINGS_TEMPLATE_IDS, wingsClassOf } from '../src/rpg/rpg-constants.js';

// Cosmetic wings (Assets/Scripts/Rpg/WingsCatalog.cs, 08/12/2026): slot 'wings' (index 8), templates 'wings-<class>-t<tier>',
// classId = the set's class, itemLevel 20 / 50 / 80, no stats, never enhanced.
const base = () => newCharacterState('wizard');
const wings = (extra = {}) => ({ uid: 'dev-wings-wizard-t1', templateId: 'wings-wizard-t1', slot: 'wings', name: 'Comet Puff Wings', rarity: 'uncommon', classId: 'wizard', itemLevel: 20, ...extra });

describe('wings', () => {
  it('mirrors the C# catalog: 6 class sets x 3 tiers, slot 8', () => {
    expect(WINGS_COUNT).toBe(18);
    expect(WINGS_KEYS[0]).toBe('warrior-t1');
    expect(WINGS_KEYS[4]).toBe('wizard-t2');
    expect(WINGS_KEYS[17]).toBe('archer-t3');
    expect(WINGS_TEMPLATE_IDS[3]).toBe('wings-wizard-t1');
    expect(SLOTS.indexOf('wings')).toBe(8);
    expect(SLOTS.indexOf('headgear')).toBe(7);
    expect(wingsClassOf('wings-archer-t3')).toBe('archer');
    expect(wingsClassOf('hat-bunny-ears')).toBeNull();
  });

  it('keeps worn wings and the other tiers in the bag', () => {
    const s = stateSchema.parse({
      ...base(),
      level: 80,
      equipment: [wings({ uid: 'w3', templateId: 'wings-wizard-t3', rarity: 'epic', itemLevel: 80, name: 'Celestial Paragon Wings' })],
      inventory: [wings(), wings({ uid: 'w2', templateId: 'wings-wizard-t2', rarity: 'rare', itemLevel: 50, name: 'Comet Dash Wings' })],
    });
    expect(s.equipment[0].slot).toBe('wings');
    expect(s.inventory.map((i) => i.templateId)).toEqual(['wings-wizard-t1', 'wings-wizard-t2']);
  });

  it('needs the tier level (Lv 20 / 50 / 80)', () => {
    expect(requiredEquipLevel({ slot: 'wings', itemLevel: 20 })).toBe(20);
    expect(requiredEquipLevel({ slot: 'wings', itemLevel: 50 })).toBe(50);
    expect(requiredEquipLevel({ slot: 'wings', itemLevel: 80 })).toBe(80);
  });

  it.each([
    ['unknown wings', { templateId: 'wings-wizard-t4' }],
    ['wings in the hat slot', { slot: 'headgear' }],
    ['a hat in the wings slot', { templateId: 'hat-bunny-ears' }],
    ['wings with stats', { stats: { atk: 5 } }],
    ['wings of another class', { classId: 'warrior' }],
    ['enhanced wings', { enhance: 3 }],
  ])('refuses %s', (_name, bad) => {
    expect(stateSchema.safeParse({ ...base(), inventory: [wings(bad)] }).success).toBe(false);
  });

  it('refuses two pairs worn', () => {
    expect(stateSchema.safeParse({ ...base(), equipment: [wings(), wings({ uid: 'w-x-2' })] }).success).toBe(false);
  });
});
