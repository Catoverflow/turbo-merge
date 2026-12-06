# Turbo Stacker

![Turbo Stacker](demo.gif)

A mod for Probably Stolen. Use a Hypertech Turbo Booster on another one to merge them. The new one gains 100 charge speed plus the inherited charge and charge speed of the merged boosters.

The bonus can be changed in the mod settings.

A consumed booster no longer destroys its battery.

合成大涡轮：可以用超科技涡轮增压器给另一个超科技涡轮增压器加速，新的增压器继承二者的速度和已有充能并获得额外的100充能速度。同时修复了被消耗的增压器电池被吞的bug。献祭充能速度加成可在模组设置中修改。

## Install

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3845487848), or copy the `TurboMerge` folder into the game's `Mods` folder. Then activate the mod in the game's mod list and restart.

## Build

Needs Mono's C# compiler (`csc` or `mcs`) and the game installed.

```sh
./build.sh            # builds into dist/TurboMerge
./build.sh install    # also copies it into the game's Mods folder
```

Set `GAME_DIR` if the game is not in the default Steam library. Built for game version 1.0.0.16.

## License

MIT
