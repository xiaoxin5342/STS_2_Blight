# Bugfix Log

## 2026-05-12 - Tezcataras's Ember Enchantment Not Working on 0-Cost Cards

### Symptom
- Tezcataras's Ember enchantment did not apply its effect to cards that already cost 0 (e.g., Clash).
- The card would fail to become free and gain Eternal keyword.

### Root Cause
- File: `Scripts/Enchantments/CustomEnchantments/BlightTezcatarasEmberEnchantment.cs`
- The `OnEnchant()` method used relative cost modification: `UpgradeBy(-Card.EnergyCost.GetWithModifiers(...))`
- When the card already costs 0, this becomes `UpgradeBy(-0)`, which does nothing.

### Fix
- Changed the cost modification from relative (`UpgradeBy`) to absolute (`SetThisCombat(0)`)
- This ensures the cost is always set to 0 regardless of the current value.

### Validation
- Code compiles without errors.
- The fix is consistent with other cost-setting patterns in the codebase (e.g., `BlightSlitherEnchantment.cs`).

---

## 2026-04-02 - Multiplayer Swift Enchantment State Divergence

### Symptom
- In multiplayer, playing a card with composite Swift enchantments could trigger checksum divergence (`StateDivergence`) and disconnect players.
- Typical context: after executing `PlayCardAction` for a card carrying both `BLIGHT_SWIFT2_ENCHANTMENT` and `BLIGHT_SWIFT1_ENCHANTMENT`.

### Root Cause
- Composite enchantment sub-entry disabled state could be written as `0,1` and then incorrectly reverted to `0` in a later callback within the same action flow.
- Runtime sub-enchantment cache key did not include disabled indices, allowing stale runtime state reuse after status updates.

### Fix
- File: `Scripts/Enchantments/Models/BlightCompositeEnchantment.cs`
- Changes:
  - Runtime cache key now includes disabled indices.
  - Re-enable attempts for already-disabled composite sub-entries are ignored (one-way consumable behavior for this mod's current composite entries).
  - Cache invalidation is forced when disabled state changes.

### Validation
- Reproduced the original scenario and confirmed no more `StateDivergence` on Swift play after fix.
- `dotnet build` succeeds.

### Notes
- If future enchantments need true `Disabled -> Normal` transitions, add explicit allowlist logic before applying this protection to those entries.
