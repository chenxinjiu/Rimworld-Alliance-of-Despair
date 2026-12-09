# 边缘世界·绝望同盟 / Desperate Alliance

为 [RimPacts](https://steamcommunity.com/sharedfiles/filedetails/?id=3762723122) 增加「绝望同盟」机制：两个原本敌对的派系，在遭到外部闪击、短期内失去大量定居点时，暂时放下仇恨、结成同盟共同抵抗；危机解除后同盟解散，恢复敌对。

## 封面与灵感

- 封面图为 AI 生成图像。
- 灵感来源：[【环世界/地鼠大冒险】停止内战！一致对外？](https://b23.tv/vfmE51U)

## 功能

- 触发：任意一方在 **30 天（游戏内半年）** 内损失 **至少 25%** 的定居点（向下取整，最低 1 个），且该方正在与第三方或玩家交战。
- 范围：仅 NPC 派系之间，玩家不会加入同盟。
- 内战豁免：只与配对中的另一方交战、没有第三方/玩家战争时，单纯内战失地不触发。
- 玩家侵略：玩家直接进攻并使 NPC 失地达到阈值，也可作为外部战争触发。
- 结盟：优先调用 RimPacts 原生 NPC 同盟（善意 100、AllyOf），并通过 RimPacts 的结束战争流程清除双方当前战争；若一方已有其他原生盟友，则不强行覆盖，改用临时停火。
- 鼠族：RimPacts 的鼠族统一战争（warBlock）在同盟期间通过本 Mod 创建的鼠族停战记录暂停；解散时只打破本 Mod 创建的停战，原有停战保留。
- 解散：30 天窗口内的历史峰值仍会让损失比例保持越线，因此通常要等峰值滑出窗口，再连续满足 `recoverHoldDays`（默认 2 天）后解散；默认不设固定时长上限。
- 信件：结盟/解散中英双语通知，可在模组设置关闭。
- 调试：模组设置可勾选「测试：忽略内战判定」，方便用开发者工具测试。

## 支持的派系

| 配对 | 派系 A | 派系 B |
|---|---|---|
| 沃芬 | 沃芬军工巨企 | 沃芬抵抗军 |
| 绮罗 | 绮罗隐居乡 | 绮罗复兴组织 |
| 龙娘 | 龙之谷 | 恶龙咆哮 |
| 鼠族 | 鼠之王国（圣花帝国） | 塔乌克罗斯军团（入侵者军团） |

派系名称在游戏中随机生成，也会因整合包/汉化而不同；上表仅表示配对的派系身份，实际以 defName 为准，见 `Defs/DesperateAlliancePairs.xml`。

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

`csproj` 里的 `RimWorldDir` 默认指向本机路径。其他环境可在构建时覆盖，无需修改源码：

```powershell
dotnet build Source/DesperateAlliance.csproj -c Release -p:RimWorldDir="D:\Steam\steamapps\common\RimWorld"
```

构建输出到 `Assemblies/DesperateAlliance.dll`。

## 兼容性 / 已知限制

- 依赖 RimPacts 当前版本的内部接口（反射调用）。RimPacts 大版本更新后若接口变化，可能需要适配。
- 失地统计从安装/读档后开始，安装前已经发生的失地不计入。
- “外部战争”按触发时该派系是否存在第三方/玩家战争判断，不能逐块追溯每个定居点的摧毁者；因此双方内战期间若同时存在外部战争，内战失地也可能满足条件。
- 原生同盟、结束战争和鼠族停战依赖 RimPacts 当前版本的内部接口；接口变化时会退回到临时停火或记录错误日志。

## 致谢

- RimPacts 作者 wowgag
- 各派系种族模组作者
- Harmony

## English

Adds a "Desperate Alliance" mechanic to RimPacts. When one of two hostile factions loses at least 25% of its settlements (rounded down, minimum 1) within 30 in-game days while at war with a third party or the player, they stop fighting and form an alliance, clearing their active war state (war history is kept). The alliance dissolves when the crisis passes. Purely internal wars do not trigger it. It applies to NPC factions only; the player never joins an alliance. Requires RimPacts and RimWorld 1.7.

Cover art is AI-generated. Inspired by the Bilibili video "【环世界/地鼠大冒险】停止内战！一致对外？": https://b23.tv/vfmE51U
