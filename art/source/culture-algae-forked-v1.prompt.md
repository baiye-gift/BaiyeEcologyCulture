# 短带分叉藻体资源

生成方式：内置 image_gen，transparent_background=true；参考用户最终批准的成熟密度概念图 exec-712f8e00-ba05-4d8a-b990-95306802d04c.png。输出原件 exec-890dacf6-ed68-4985-bcfd-d7451628f138.png，逐字节复制为 culture-algae-forked-v1.png，原始 RGBA 未改写。

最终提示词：

Use case: precise-object-edit. Production game sprite asset derived from approved algae in reference image. Create an isolated sprite sheet of SIX SEPARATE small algae clumps on genuinely transparent background, no pool, no housing, no water, no shadows outside sprites, no text. Arrange exactly 3 columns x 2 rows with wide transparent gutters. Each clump is a flattened short strap-like forked thallus matching reference algae, dark olive-green edge, medium jade-green face with yellow-green highlights. Each has 3-5 stout short irregular flattened branches with blunt forked tips, continuous flat blades, NO cylindrical stems, NO hair, NO lotus leaves, NO grass blades, NO coral dots. All clumps lean slightly sideways, dense compact asymmetric fan silhouette, one shared basal attachment on bottom. Vary branching shapes between six, keep same artistic style. Oxygen Not Included game style: hand inked dark purple-black organic outlines, flat chunky painted shading, slightly quirky industrial-cartoon botanical prop. Broad enough branches to remain readable when reduced to 20 pixels high. Orthographic front/very slight above view, no 3D realism. Preserve approved forked algae morphology; sprites only.

导入：tools/build-f-anims.py 裁分透明单体、缩放合成 51 档生长帧；固定随机种子 20261107。内壁、网床、浅水、流动与灯光使用既有可编辑原生资源编译流程。美术为游戏化表达，不宣称与真实微藻形态一致。
