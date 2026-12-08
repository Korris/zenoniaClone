import gemShopCatalog from './gem-shop-catalog.json' with { type: 'json' };

// Mirrors Assets/Scripts/Rpg/MountRules.cs. boar = the free basic mount (always owned, never stored). Gold mounts are bought with Gold on the zone
// (AccountMounts.Buy); premium mounts only come from the Star Gem shop (services/wallet-service.js), priced HERE by gem-shop-catalog.json.
// ZenoniaSkills.Tests StarGemCatalogTests keeps the catalog equal to the C# table.
export const FREE_MOUNT_ID = 'boar';
export const GOLD_MOUNT_IDS = ['galebeak', 'stag'];
export const GEM_CATALOG = gemShopCatalog;
export const PREMIUM_MOUNT_IDS = gemShopCatalog.map((e) => e.mountId);
/** Mounts an account can own (stored in AccountState.mounts). */
export const OWNABLE_MOUNT_IDS = [...GOLD_MOUNT_IDS, ...PREMIUM_MOUNT_IDS];
/** Mounts a character can have picked (SaveData.mountPick). */
export const ALL_MOUNT_IDS = [FREE_MOUNT_ID, ...OWNABLE_MOUNT_IDS];
