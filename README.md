# GaN's *InvertedWorld* Experiments

尝试用Unity引擎复刻Blender的《跳舞的线》饭制作品[Inverted World](https://www.bilibili.com/video/BV1qr4Qz8ERB)。

感谢[Hatcat](https://space.bilibili.com/315604767)给我提供的一些宝贵思路。

从10月份Inverted World发布以来，我就一直想要在Unity里面移植它。这个仓库就是我过去一个月废寝忘食的成果，克服了特别多的困难，终于关卡初具雏形，我也在这个过程中学到的许多Unity和Blender的技术。

然而，我在这个工作上面付出了太多太多，已经远超我所能接受的范围，总是解决一个问题后就会有新的问题，外加学业压力，我早已精疲力竭。现在许多同行都在复刻Inverted World，几乎没做过别的作品的我深知自己卷不过同行，于是选择放下移植工作，将目前的成果开源，供各位同行参考，希望能够给到大家一些启发。

在MIT协议的规定下，任何人都可以自由使用本仓库的内容，进行优化或者实验，前提是注明来源（本仓库），当然也欢迎PR。如果有饭制合集想要在本仓库内容的基础上收录关卡，务必经过原作者本人（[抛瓦尔第Powaildi](https://space.bilibili.com/88537122)）的同意。

## Structure

- `Misc`文件夹中是对原工程中的有关内容（shader/模型等）做的针对性移植；
- `CollectionScripts`文件夹中为关卡内用到的一些DLFC脚本和触发器，由于DLFC暂未开源其模板，这里只能用dummy code代替；

- 关卡的主TimeLine在`Camera`下，它是全关唯一用到的相机，虽然场景中还有别的相机散落各处；
- `Scene1` `Scene2` `Scene3New`为各场景使用的模型，只是按照Blender工程大致分类，不是绝对的，而且这些模型有一些是以世界原点为中心的，请务必注意；
- `CYLINDER LINE CUBE`这个物体是第三个场景弯曲阶段的线头，其位移逻辑位于场景中`Scene3/Circle Part/CylinderRef`下的`CylinderLineMapper`中；
- 旋转段石头路的生成逻辑是借助Compute Shader实现的，因此在场景中无法选中。若不使用Compute Shader，可以在`PathLineP3Compute`脚本所在物体的组件中改为启用`PathLineP3BruteForce`并简单更改shader（当然这种方式也无法选中）。注意，这两种方式显然都不是最佳的方式，均存在很大的优化空间。