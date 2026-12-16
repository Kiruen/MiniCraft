# MiniCraft

[English](README.md) | **简体中文**

一个用 **C# 和 OpenGL 4.1** 构建的 Windows 第一人称体素沙盒。从毕业设计起步，现在可以探索程序生成的地形、采集和建造、飞行，以及用火把和灯照亮地下空间。

[新版源码与便携版构建](https://github.com/Kiruen/MiniCraft/tree/codex/modernize) · [操作指南](#游戏操作) · [引擎实现](#引擎实现)

![湖岸的花丛、草地和水面，游戏实机渲染](docs/media/lakeside.png)

## 游戏里能做什么

- 拆取方块并放回世界。收集原木后可以合成木板，双格门可以开关。
- 从材料库选取石材、砌砖、木板、金属、陶瓷、矿石和织物。建造材料与灯具共有 **58 种**。
- 徒步或飞行探索按需加载的区块。地图编辑、背包和当前位置保存在 NBT 存档中。

![游戏内全部 58 种材料及灯具的贴图总览](docs/media/material-palette.png)

### 地下照明

火把和琥珀灯的光会逐格衰减，实心方块会阻挡传播。下图是同一间地下石室点灯前后的实机帧缓冲截图。

| 点灯前 | 点亮琥珀灯 |
| --- | --- |
| ![未点灯的石室](docs/media/cave-unlit.png) | ![琥珀灯照亮墙面、地板和天花板](docs/media/cave-lantern.png) |

## Windows 便携版

从新版分支构建。需要 Git、支持 .NET Framework 4.7.2 的 MSBuild 和目标包。

```powershell
git clone --branch codex/modernize https://github.com/Kiruen/MiniCraft.git
cd MiniCraft
.\package.ps1
```

在 `artifacts\portable\MiniCraft` 中双击 `MiniCraft.exe`，选择「单人游戏」并进入 `map0`。整份文件夹可以移动，`assets`、`libraries` 和 `saves` 随程序一起走。运行需要 Windows .NET Framework 4.7.2 或更新版本，以及支持 OpenGL 4.1 的显卡驱动。

重新打包会保留目标目录中已有的存档。可以用 `-SaveSource <目录>` 向新的便携目录导入旧版 `Asset\Map` 中的存档。

## 游戏操作

| 按键 | 操作 |
| --- | --- |
| `W/A/S/D`、鼠标 | 移动、转向 |
| `Space`、`Ctrl`、`Shift` | 跳跃、冲刺、潜行 |
| 双击 `Space` 或按 `F` | 切换飞行。飞行时用 `Space` 上升、`Shift` 下降 |
| 左键、右键 | 采集、放置或开关门 |
| 滚轮、`1–0` | 选择快捷栏物品 |
| `E`、`R` | 打开材料库、将选中的原木合成木板 |
| `Esc`、`F3` | 暂停并释放光标、切换调试信息 |

## 引擎实现

- **地形和流送**：以 `16×16×16` 的区块组织体素，用确定性噪声生成地形，后台分批装载，主线程安排网格重建与光照上传。
- **渲染**：对普通不透明方块做贪心网格合并，纹理在合并面上保持平铺。区块网格缓存在 GPU 上，植被、水和门等仍走实例化路径。
- **模拟**：玩家移动采用 120 Hz 固定时间步，DDA 网格遍历用于拾取。便携包可以用 `.\test-game.ps1` 跑实机渲染、灯光、碰撞和存档回归。

<details>
<summary>毕业设计时期的截图</summary>

![早期版本截图一](https://user-images.githubusercontent.com/21328219/176918156-cbd28696-f5ef-4eef-983a-13cfb5a32bcd.png)

![早期版本截图二](https://user-images.githubusercontent.com/21328219/176920051-135229f3-d02c-45c4-be6c-2418298aa543.png)

![早期版本截图三](https://user-images.githubusercontent.com/21328219/176924629-ea27df80-7ebc-42e1-9685-f70152b162d5.png)

</details>
