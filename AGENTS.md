# PTBnv 开发规范

## 代码风格

- 修改或新增 C# 代码后，在 `PTBnv` 工程目录执行 `csharpier format .`。

## Hook 命名

- 用于 Harmony Hook 的类统一命名为 `OverrideXXX`。
- Hook 方法统一使用 `XXXPrefix` 或 `XXXPostfix` 命名，其中 `XXX` 应明确对应被 Hook 的方法或行为。
- Hook 迭代器时，先创建 XXXLocal，再在 XXXPerfix 中改变返回值（旧代码存在直接 hook MoveNext 的，这些旧代码不用管）

## 工程组织

- 通用函数、可复用的适配器和辅助逻辑统一放在 `Utils` 文件夹下。
- Hook 类和具体业务逻辑放在相应的 `ClassHook` 文件夹下，避免将通用工具代码放入 Hook 文件。

## 注意事项

Melonloader hook il2cpp 时反编译出的 C# 可以外部使用类的私有方法和成员，但 Bepinex 不行
