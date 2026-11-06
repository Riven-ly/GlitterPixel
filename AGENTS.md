# 项目约定

- `Assets/Scripts/Manager/UIBase.cs` 和 `Assets/Scripts/Manager/UIManager.cs` 是公共 UI 框架文件，后续保持原样；只有用户明确要求修改这两个文件时才可编辑。
- UI 业务需求在面板、视图和业务路由中实现。
- 业务关闭界面统一调用 `Hide()` 或 `UIManager.HideUI<T>()`；`RightAwayHide()` 仅允许在 `UIManager` 内部调用，其他代码和验证代码均不使用。
- 所有按钮事件必须由脚本直接绑定和解绑（例如 `AddListener` / `RemoveListener`）；禁止在 Inspector、场景或预制体中配置 `On Click()` 持久监听，也禁止通过其他序列化 UnityEvent 间接绑定按钮动作。按钮和处理函数使用明确的代码引用，不用反射或方法名字符串自动转接。
- UI 设计基准为 1080×1920，锚点按控件功能设置。安全区域适配由用户负责，不主动新增安全区策略。
- 禁止在 `Update`、`LateUpdate` 等逐帧回调中轮询刷新业务 UI 状态。谁修改数据或状态，谁在操作入口、变更事件或初始化时刷新；仅计时器、动画、输入检测等确实需要逐帧处理的过程保留 Tick。
- 禁止新增或保留专用验证、测试、回归检查、对比基线及临时验证脚本，包括 Editor 验证菜单和构建前验证。功能由用户手动校验；默认只做必要的编译检查，不自动进入 Play 模式运行校验。
