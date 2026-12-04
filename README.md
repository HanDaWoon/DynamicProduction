# Dynamic Production

[한국어](README.ko.md) · [Paradox Mods](https://mods.paradoxplaza.com/mods/170618/Windows)

Dynamic Production adjusts production multipliers in Cities: Skylines II using the city's measured production and consumption. Open the production button in the upper left to see daily output, daily use and the multiplier actually in effect for each resource. The panel follows the game language and supports Korean, with English as the default for other languages.

## Choosing a multiplier

Each of the ten extracted resources and the industry sector has its own setting. In the **Multiplier** column, select **Auto**, then choose a value from 1× to 5× in steps of 0.25. Changes take effect even while the game is paused. For example, selecting **2×** for cotton changes its button to **Manual 2×**. Other resources continue using their own settings.

Return a row to **Auto** to resume automatic adjustments from its last manual value at the next supply assessment. The city save records each row's mode and multiplier.

Opening the picker with the keyboard focuses the current setting. Use the left and right arrows to move between values, or Home and End to jump to the first and last choices. Press Enter or Space to apply a value, or Esc to close the picker.

## How automatic production works

Every 45 minutes of in-game time, the mod reads the daily production and consumption figures reported by the game. After eight observations, it uses their totals to choose the next multiplier.

| Observations over six in-game hours | Next adjustment |
| --- | --- |
| Local production is positive and below 90% of consumption | Increase by 0.25 |
| Production is at least 90% and below 120% of consumption | Keep the current multiplier |
| Production is at least 120% of consumption, or local production or consumption is zero | Decrease by 0.25 |

Multipliers stay between 1× and 5×. For ore, coal, stone, oil, grain, vegetables, livestock, cotton, fish and wood, each multiplier applies to that resource's extraction recipe. For industry, the mod adjusts the shared industrial efficiency using totals for processed goods and office products that the city both produces and consumes. The consumption figures follow the game's production panel and cover recorded use. Demand that never resulted in a trade is outside that measure.

A city starts at 1× when first used with the mod. The save includes observations already collected toward the next assessment. When you switch cities or unload the mod, it restores the values it still controls. If Production Master is also loaded, Dynamic Production suspends its adjustments.

## Build, verify and install

Dynamic Production **1.2.0** was built and tested with the game DLLs from Cities: Skylines II **1.7.0f1** on Windows. The bounds, adjustment size and supply thresholds are in [ProductionPolicy.cs](src/ProductionPolicy.cs). With the game installed, run these commands from the repository root in PowerShell 7.

```powershell
.\build.ps1
.\verify.ps1
```

If the game is outside the default Steam library, pass the game directory to both scripts with `-GamePath`. The verification script checks automatic adjustment thresholds, resuming automatic control after a manual setting, and compatibility with older city saves. With Node.js, run `node verify-ui.mjs` to check language switching and keyboard selection without launching the game.

To install your local build, close the game, copy the generated `dist/DynamicProduction` folder into `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods`, then start the game.
