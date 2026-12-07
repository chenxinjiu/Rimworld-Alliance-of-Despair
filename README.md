# 边缘世界·绝望同盟 / Desperate Alliance

为 [RimPacts](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122) 增加「绝望同盟」机制：两个原本敌对的派系，在遭到外部闪击、短期内失去大量定居点时，暂时放下仇恨、结成同盟共同抵抗；危机解除后同盟解散，恢复敌对。

## AI 声明

本 Mod 的代码与文本由 AI 辅助生成，经人工测试与调整。

## 功能

- 触发：任意一方在 **30 天（游戏内半年）** 内损失 **至少 25%** 的定居点（向下取整，最低 1 个）。
- 内战豁免：如果双方正在互相交战，单纯内战造成的失地不触发；需要同时存在外部战争。
- 结盟：优先调用 RimPacts 原生 NPC 同盟（善意 100、AllyOf），并清除双方的当前战争记录，外交面板不再显示“战争中”。
- 鼠族：RimPacts 的鼠族统一战争（warBlock）在同盟期间通过鼠族停战记录暂停，解散后恢复。
- 解散：连续 2 天不再满足 25% 损失后解散，恢复敌对；默认不设固定时长上限。
- 信件：结盟/解散中英双语通知，可在模组设置关闭。
- 调试：模组设置可勾选「测试：忽略内战判定」，方便用开发者工具测试。

## 支持的派系

| 配对 | 派系 A | 派系 B |
|---|---|---|
| 沃芬 | 沃芬军工巨企 | 沃芬抵抗军 |
| 绮罗 | 绮罗隐居乡 | 绮罗复兴组织 |
| 龙娘 | 龙之谷 | 恶龙咆哮 |
| 鼠族 | 鼠之王国（圣花帝国） | 塔乌克罗斯军团（入侵者军团） |

派系名称会因整合包/汉化而不同，实际以 defName 为准，见 `Defs/DesperateAlliancePairs.xml`。

## 依赖

- RimWorld 1.7
- [RimPacts](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122)（必须）
- Harmony（RimPacts 的依赖）
- 上表中各派系所属的种族模组

## 安装

### 创意工坊

订阅后启用，加载顺序会自动排在 RimPacts 之后。

### 手动

将整个文件夹放入：

```
.../RimWorld/Mods/DesperateAlliance
```

确保 `Mods/DesperateAlliance/About/About.xml` 存在。

## 配置

编辑 `Defs/DesperateAlliancePairs.xml`，每对可单独设置：

| 字段 | 默认 | 说明 |
|---|---|---|
| `lossFraction` | 0.25 | 触发所需失地比例 |
| `lossWindowDays` | 30 | 统计窗口（天） |
| `recoverHoldDays` | 2 | 恢复判定需要持续的天数 |
| `maxAllianceDays` | 0 | 同盟最长天数，0 = 不限制 |
| `cooldownDays` | 10 | 解散后再次触发的冷却 |
| `useNativeAlliance` | true | 是否调用 RimPacts 原生同盟 |
| `suspendWarBlock` | false | 是否暂停 RimPacts 强制战争（鼠族） |
| `bitterFeud` | false | 是否使用“世仇”版信件文本 |

## 从源码构建

需要 .NET 10 SDK。

```powershell
dotnet build Source/DesperateAlliance.csproj -c Release
```

`csproj` 里的 `RimWorldDir` 默认指向 `E:\steam\steamapps\common\RimWorld`，按自己的安装路径修改。构建输出到 `Assemblies/DesperateAlliance.dll`。

## 兼容性 / 已知限制

- 依赖 RimPacts 当前版本的内部接口（反射调用）。RimPacts 大版本更新后若接口变化，可能需要适配。
- 失地统计从安装/读档后开始，安装前已经发生的失地不计入。
- 鼠族在同盟期间通过 RimPacts 的鼠族停战系统暂停统一战争；解散后由 RimPacts 恢复。

## 致谢

- RimPacts 作者 wowgag
- 各派系种族模组作者
- Harmony

## English

Adds a "Desperate Alliance" mechanic to RimPacts. When one of two hostile factions loses at least 25% of its settlements (rounded down, minimum 1) within 30 in-game days due to an external war, they stop fighting and form an alliance, clearing the active war state. The alliance dissolves when the crisis passes. Purely internal wars do not trigger it. Requires RimPacts and RimWorld 1.7.

This mod was developed with AI assistance (code and text), then tested and adjusted by a human.
