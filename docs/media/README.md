# 图例来源 / Media provenance

`architecture.svg`, `pairing.svg`, `session-flow.svg`, `screen-modes.svg` are new generic vector diagrams for this project. They describe roles and workflow, not live infrastructure. There are no real endpoints, keys, PIN values or device identifiers.

The five PNG interface illustrations are native Robolectric fixture renders from the accepted keyboard/drawer implementation. The rendering tests are in [PcKeyboardTest](../../android-integrated/app/src/test/java/cn/niguang/launcher/PcKeyboardTest.java). They use a plain generic background, generic titles and test data, never the author's live desktop, app files or personal wallpaper. Formalization preserves the application UI code.

在发布复查中检查了图片元数据。以后补截图时，继续使用隔离数据；不要把真实隧道二维码、桌面照片、账号、通知、状态栏身份或配对码放进本目录。图像不能靠只删除 EXIF 就认定安全，画面内容也要逐项审阅。
