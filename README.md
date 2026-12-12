# MiniCraft

## Windows 便携版

在源码目录运行 `.\package.ps1` 会生成 `artifacts\portable\MiniCraft`。复制整个目录后，双击其中的 `MiniCraft.exe` 即可进入游戏。运行需要支持 OpenGL 4.1 的显卡驱动和 Windows .NET Framework 4.7.2 或更新版本。

- `assets` 存放配置、纹理和字库。
- `libraries` 存放游戏依赖库。
- `saves` 存放地图及其备份，`saves\structures` 存放建筑模板。

重新运行打包脚本时，现有地图与建筑模板会保留。用 `-SaveSource <目录>` 可以为新便携目录导入旧版的 `Asset\Map`。运行 `.\test-game.ps1` 可以从另一个工作目录验证便携版的实际渲染和存档读写。

## 介绍
大四的毕设，用C#+OpenGL4.1从零实现了一个类似Minecraft的沙盒游戏。
由于时间仓促+从头学的OpenGL，仅仅实现了最基本的部分：<br /> 
* 摄像机、天空盒、物体的拾取(用来实现交互，如放置/销毁等)、物理引擎(重力、碰撞检测)等<br /> 
* 可以绘制不同材质的方块（泥土、玻璃、树叶、水、门(具有交互性)）<br /> 
* 地图整体使用噪声算法随机生成（可以生成平原、岩石层、胡泊、海洋、树林、花丛、村庄等基础地形模块），并且保证整个游戏生命周期内的地图是固定、唯一的（像MC一样使用了随机数种子）<br /> 
* 采用视锥体剔除、面隐藏、遮挡剔除等手段减少渲染对象的量<br /> 
* 以区块(32×32×32)为单位组织方块，实现了区块的缓存管理、动态装卸，能够在不影响感观的前提下尽量减少内存占用与渲染量<br /> 
* 地图可以保存、加载（使用和MC一致的NBT地图格式）<br /> 
* 内含一个简陋的命令系统（支持例如sethome、tp、复制粘贴模型等命令）<br /> 

## 效果展示
![image](https://user-images.githubusercontent.com/21328219/176918156-cbd28696-f5ef-4eef-983a-13cfb5a32bcd.png)

![image](https://user-images.githubusercontent.com/21328219/176920051-135229f3-d02c-45c4-be6c-2418298aa543.png)

![image](https://user-images.githubusercontent.com/21328219/176924629-ea27df80-7ebc-42e1-9685-f70152b162d5.png)
