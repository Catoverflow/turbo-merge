# Turbo Stacker

![Turbo Stacker](demo.gif)

A mod for Probably Stolen. Use a Hypertech Turbo Booster on another one to merge them. The new one gains 100 charge speed plus the inherited charge and charge speed of the merged boosters.

The bonus can be changed in the mod settings.

A consumed booster no longer destroys its battery.

Hypertech Module Programmers merge the same way: the new one gains 20 charges per night plus the inherited charges and charges per night of the merged programmers (also in the settings). Its power draw rises with its charges per night, so it needs a power source that can give that much each night, such as a Current Converter. The consumed programmer's power source and module are moved out first.

合成大涡轮：可以用超科技涡轮增压器给另一个超科技涡轮增压器加速，新的增压器继承二者的速度和已有充能并获得额外的100充能速度。同时修复了被消耗的增压器电池被吞的bug。献祭充能速度加成可在模组设置中修改。

超科技模组编程器也可以这样合并：新的编程器继承二者的可用次数和每晚增加的可用次数，并额外获得每晚 20 次（可在模组设置中修改）。功耗随每晚增加的可用次数一起提高，需要每晚能供这么多电的电源，比如电流转换器。被消耗的编程器里的电池和模组会先取出来。

## Install

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3845487848), or copy the `TurboMerge` folder into the game's `Mods` folder. Then activate the mod in the game's mod list and restart.

## Build

Needs Mono's C# compiler (`csc` or `mcs`) and the game installed.

```sh
./build.sh            # builds into dist/TurboMerge
./build.sh install    # also copies it into the game's Mods folder
```

Set `GAME_DIR` if the game is not in the default Steam library. Built for game version 1.0.1.5.

## License

MIT
