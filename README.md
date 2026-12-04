# Dynamic Production

[한국어](README.ko.md) · [Paradox Mods](https://mods.paradoxplaza.com/mods/170618/Windows)

Dynamic Production adjusts production multipliers in Cities: Skylines II using the city's measured production and consumption. Open the production button in the upper left to see daily output, daily use and the multiplier actually in effect for each resource. The panel follows the game language and supports Korean, with English as the default for other languages.

For the published version, add Dynamic Production to your active Paradox Mods playset, launch the game and load your city. If you previously installed a local build, use one copy at a time. [Get Dynamic Production on Paradox Mods](https://mods.paradoxplaza.com/mods/170618/Windows)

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

For example, suppose ore is on **Auto** at 1.5×, and each of eight samples reports 80 units produced per 100 consumed. The next target is 1.75×. If production is zero for all eight samples, the target falls to 1.25× from the same starting point. Raising a recipe multiplier requires an existing local producer to have an effect.

## Reading the applied multiplier

**Multiplier** is the requested setting. **Applied** is what the mod can verify on the game's production recipes. Recipes produce whole units. For example, a recipe with a base output of two and a target of 1.25× rounds 2.5 units up to three, so **Applied** shows 1.5×. A dash means the mod could not establish one common value for that row. This can happen when a recipe is unavailable, effective multipliers differ across recipes, or another mod controls the same value.

## Other production mods, saves and removal

Dynamic Production pauses its adjustments and shows a warning if Production Master is loaded. For other mods that edit extraction recipes or the shared industrial efficiency, it checks the current value against the original or its own last change. If those values disagree, Dynamic Production yields control of that entry for the rest of the city session.

A new city starts at 1×. Each save records the manual settings, automatic multipliers and unfinished observation window, so an assessment can continue after reloading. When you switch cities or unload the mod, it restores the recipe and efficiency values it still controls. The mod does not undo goods that companies already produced. To stop using the published version, disable it in the playset before the next launch. For a local build, close the game and remove the `DynamicProduction` folder from `Mods`.

## If the panel is waiting or a value stays unchanged

- If the panel is waiting for statistics, let the simulation advance until the game publishes its production figures. Check whether the panel shows a Production Master warning.
- If a manual value stays fixed across a six-hour assessment, select **Auto** to resume automatic changes. Automatic values can also stay fixed inside the 90%–120% band or at the 1× and 5× bounds.
- For a load or recipe issue, search for `[DynamicProduction]` in `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Player.log`. The **City ready** entry reports how many extraction resources the mod resolved and whether city statistics were available at load time.

## Build, verify and install

Dynamic Production **1.2.0** was built and tested with the game DLLs from Cities: Skylines II **1.7.0f1** on Windows. The bounds, adjustment size and supply thresholds are in [ProductionPolicy.cs](src/ProductionPolicy.cs). With the game installed, run these commands from the repository root in PowerShell 7.

```powershell
.\build.ps1
.\verify.ps1
```

If the game is outside the default Steam library, pass the game directory to both scripts with `-GamePath`. The verification script checks automatic adjustment thresholds, resuming automatic control after a manual setting, and compatibility with older city saves. With Node.js, run `node verify-ui.mjs` to check language switching and keyboard selection without launching the game.

To install your local build, close the game, copy the generated `dist/DynamicProduction` folder into `%USERPROFILE%\AppData\LocalLow\Colossal Order\Cities Skylines II\Mods`, then start the game.
