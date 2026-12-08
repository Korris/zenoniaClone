import { describe, expect, it } from 'vitest';
import { applyOps } from '../src/rpg/inventory-ops.js';
import { newCharacterState } from '../src/rpg/item-validation.js';
import { EQUIP_LEVEL_BY_TIER, MAX_LEVEL, requiredEquipLevel } from '../src/rpg/rpg-constants.js';

// Mirrors Assets/Scripts/Rpg/EquipLevel.cs (tests in Tests/dotnet/ZenoniaSkills.Tests/EquipLevelTests.cs).
const stats = { atk: 10, def: 0, maxHp: 0, maxMp: 0, critChance: 0, speedMult: 0 };
const weapon = (uid) => ({ uid, templateId: 'sword', slot: 'weapon', name: 'Test Sword', rarity: 'common', classId: 'warrior', itemLevel: 1, enhance: 0, stats });
const armor = (uid) => ({ uid, templateId: 'leatherVest', slot: 'armor', name: 'Test Armor', rarity: 'rare', classId: '', itemLevel: 3, enhance: 0, stats });
const stateAt = (level, inventory, equipment = []) => ({ ...newCharacterState('warrior'), level, inventory, equipment });
const at = (uid, itemLevel, extra = {}) => ({ ...weapon(uid), itemLevel, ...extra });

describe('equip level by art tier', () => {
  it('has 10 tiers ending at the max level', () => {
    expect(EQUIP_LEVEL_BY_TIER).toEqual([1, 10, 20, 30, 40, 50, 60, 70, 80, 90]);
    expect(EQUIP_LEVEL_BY_TIER[9]).toBe(MAX_LEVEL);
  });
  it('tier = itemLevel / 10, enhancement ignored, armor gated too, pets free', () => {
    expect(requiredEquipLevel(at('a', 1))).toBe(1);
    expect(requiredEquipLevel(at('a', 10))).toBe(10);
    expect(requiredEquipLevel(at('a', 59))).toBe(50);
    expect(requiredEquipLevel(at('a', 95, { enhance: 9 }))).toBe(90);
    expect(requiredEquipLevel({ ...armor('x'), itemLevel: 34 })).toBe(30);
    expect(requiredEquipLevel({ uid: 'p', slot: 'pet', itemLevel: 90 })).toBe(1);
  });
});

describe('equip op', () => {
  it('rejects below the level, nothing applied', () => {
    expect(() => applyOps(stateAt(29, [at('w', 35)]), [{ type: 'equip', uid: 'w' }])).toThrow(/Requires level 30/);
    expect(() => applyOps(stateAt(29, [{ ...armor('h'), itemLevel: 30 }]), [{ type: 'equip', uid: 'h' }])).toThrow(/Requires level 30/);
  });
  it('accepts at the level', () => {
    const next = applyOps(stateAt(30, [at('w', 35)]), [{ type: 'equip', uid: 'w' }]);
    expect(next.equipment.map((e) => e.uid)).toEqual(['w']);
  });
  it('already-worn gear above the level stays; unequip works', () => {
    const s = stateAt(5, [], [at('w', 90)]);
    expect(applyOps(s, [{ type: 'unequip', slot: 'weapon' }]).inventory.map((i) => i.uid)).toEqual(['w']);
  });
});

describe('two-handed Warrior (greatsword only, 08/12/2026)', () => {
  const shield = (uid) => ({ ...weapon(uid), templateId: 'shield', slot: 'offhand', name: 'Kite Shield' });
  const book = (uid) => ({ ...weapon(uid), templateId: 'spellbook', slot: 'offhand', classId: 'wizard', name: 'Spellbook' });
  it('a Warrior cannot equip anything in the offhand', () => {
    expect(() => applyOps(stateAt(10, [shield('s')]), [{ type: 'equip', uid: 's' }])).toThrow(/both hands/);
  });
  it('other classes keep their offhand', () => {
    const s = { ...newCharacterState('wizard'), level: 10, inventory: [book('b')] };
    expect(applyOps(s, [{ type: 'equip', uid: 'b' }]).equipment.map((e) => e.uid)).toEqual(['b']);
  });
});
