# 空值回调 · Null Revert

简体中文 | [English](README.md)

适用于 **《杀戮尖塔 2》（Slay the Spire 2）** 的独立原卡回调模组，基于游戏 **v0.115.0** 制作并验证。

本模组**直接在原版卡牌上进行修改**：不生成新卡牌，也不禁用旧卡牌。原有卡组、存档、卡牌池、图鉴统计与全部语言本地化均继续使用同一个原始卡牌 ID。

## 修改内容

| 项目 | 原版 | 回调后 |
|---|---|---|
| 未升级施加虚弱 | 1 层 | **2 层** |
| 升级后施加虚弱 | 2 层 | **3 层** |
| 伤害 | 10（升级后 13） | 不变 |
| 充能黑暗 | 1 | 不变 |

由于虚弱数值来自 `PowerVar<WeakPower>` 动态变量，卡牌描述会在**全部 17 种游戏语言**中自动更新，本模组不包含任何本地化或 PCK 资源覆盖。

## 兼容性设计

- **零框架依赖**：不依赖 BaseLib / RitsuLib。
- **无 PCK**（`has_pck: false`），不会与其他模组争抢美术/文本资源。
- 运行时使用 Harmony 直接修改 `MegaCrit.Sts2.Core.Models.Cards.Null`；卡牌类型通过反射解析，并带有按类名兜底的查找逻辑，即使游戏调整命名空间也不会导致 DLL 加载失败。
- **五层独立防护**（每层单独 `try/catch` 安装，互不影响）：
  1. `Null.CanonicalVars` getter：将规范 `WeakPower` 基础值设为 `2`，所有新生成卡牌、克隆、降级与预览均以此为准。
  2. `CardModel.DynamicVars` getter（仅作用于 Null）：自愈式校验，按升级等级强制为 `2` / `3`。
  3. `Null.OnUpgrade` postfix：即使其他模组改动升级流程，升级后仍固定为 `3`。
  4. `CardModel.UpgradeInternal` postfix（仅作用于 Null）：覆盖其他升级路径。
  5. `Null.OnPlay` prefix：确保打出卡牌时传给 `PowerCmd.Apply<WeakPower>` 的数值精确为 `2` / `3`。
- 未来游戏更新若改名某个成员，其余层仍会保持回调生效，并在日志中标出失效的那一层。manifest 中 `affects_gameplay: true`，可正常参与联机玩法模组校验。

## 安装方法

1. 推荐在 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3866715436) 订阅；也可手动将 `NullRevert.dll` 与 `NullRevert.json` 放入：
   ```
   <Steam>/steamapps/common/Slay the Spire 2/mods/NullRevert/
   ```
2. manifest 声明 `has_dll: true`、`has_pck: false`、`min_game_version: "0.115.0"`。
3. 启动游戏即可；模组存档与原版存档相互独立。

## 从源码构建

需要 .NET SDK 9.0+ 与本地《杀戮尖塔 2》安装（从游戏目录 `data_sts2_windows_x86_64` 引用 `sts2.dll`、`0Harmony.dll`、`GodotSharp.dll`，这些游戏专有 DLL **不包含**在本仓库中）。

```bash
dotnet build NullRevert.csproj -c Release -o content
cp NullRevert.json content/
```

自定义游戏路径：

```bash
dotnet build NullRevert.csproj -c Release -p:Sts2DataDir="D:\Games\Slay the Spire 2\data_sts2_windows_x86_64" -o content
```

生成的 `content/` 目录即可直接用于 Mega Crit 的 `ModUploader.exe` 上传。

## 文件说明

- `src/ModEntry.cs`：`[ModInitializer]` 入口与多层 Harmony 补丁安装。
- `src/NullCardPatches.cs`：五层原卡就地补丁。
- `NullRevert.json`：游戏模组 manifest。
- `design/make_previews.py`：创意工坊预览图生成脚本。
- `workshop/image.png`、`workshop/previews/`：创意工坊预览图。

## 许可

源码采用 MIT 许可（见 `LICENSE`）；《杀戮尖塔 2》的游戏资源与程序集归 Mega Crit Games 所有，本模组不分发这些内容。
