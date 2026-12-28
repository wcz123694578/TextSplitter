# TextSplitter

适用于 VEGAS Pro 18.0 的「字幕与文字」逐字分割脚本，基于 .NET Framework 4.8.1。界面使用 WPF，颜色来自当前 VEGAS 皮肤。

## 使用

1. 在时间线上选中一个或多个 VEGAS「字幕与文字」视频事件。
2. 通过「工具 → 脚本 → 运行脚本」打开 TextSplitter.Presentations\bin\Release\TextSplitter.dll。
3. 检查新增轨道数量和轨道运动坐标，点击「逐字分割」。坐标以画面中心为原点，向右、向上为正。
4. 原事件默认保留并静音。若取消勾选，原文字与分割结果会同时显示。可用 Ctrl+Z 撤销分割。

每个可见文字单独使用一个生成媒体和一条视频轨道，锚点和位置恢复为中心。空格和换行参与排版，不单独建轨。脚本读取本机 TextGen 引擎的字符边界，保留原始字距、行距、字号及静态轨道平移。图层中心对应排版框中心，标点等字形保留字体自身的留白。

## 适用范围

请使用方形像素、与工程同尺寸的生成媒体、透明背景和普通二维轨道。动画、非默认裁切、轨道旋转或缩放、父子合成、效果和转场等复杂情况会被拦截。连字、复杂文字塑形和组合表情未验证。轨道运动的亚像素采样可能使边缘略有变化。

## Visual Studio 调试

打开 TextSplitter.slnx，选择 Debug，在 EntryPoint.cs 的 FromVegas 方法内设置断点。按 F5 启动 VEGAS，选中字幕事件，通过「工具 → 脚本 → 运行脚本」加载 TextSplitter.Presentations\bin\Debug\TextSplitter.dll。

## 构建和验证

项目使用 Microsoft.NET.Sdk，目标为 .NET Framework 4.8.1（net481），平台为 x64。需要安装 .NET SDK、.NET Framework 4.8.1 Targeting Pack 及 Visual Studio 的 .NET 桌面开发工作负载。运行下列命令可分别生成调试版和发布版。

```powershell
dotnet build TextSplitter.slnx -c Debug
dotnet build TextSplitter.slnx -c Release
```

默认从 D:\Program Files\VEGAS\VEGAS Pro 18.0 引用程序集。若 VEGAS 18 安装在其他目录，可修改项目中的 VegasDir，调试配置也会使用该路径。无需复制 VEGAS 程序集。

在 Windows PowerShell 5.1 下执行 tests\Layout.ps1，测试中英文、空格、分行、单字居中、缩放和锚点。安装路径不同需同步修改测试中的路径。

tests 中的 before.png 和 after.png 是 VEGAS 18 的 1920×1080 默认中心锚点对比。before2.png 和 after2.png 使用左上锚点、位置 (0.3, 0.7)、缩放 0.65、字距 0.34、行距 1.25 和混合字号。两组样例按灰度大于 25 的像素测量，字形投影边界最大变化为 1 像素。
