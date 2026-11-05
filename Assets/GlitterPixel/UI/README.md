# GlitterPixel UI

场景保留 GameManager、UIManager、AudioManager、事件系统，以及 Canvas 和七个空分层。Canvas 使用现有 Main Camera 渲染，不创建独立 UI 相机。基础设施使用场景独立节点；界面不保存在场景中。

Canvas 为 Screen Space Camera，CanvasScaler 为 1080 × 1920、Expand。

| 节点 | Canvas 排序 |
| --- | ---: |
| LobbyScene | 10 |
| GameScene | 200 |
| Layer1 | 500 |
| PlayerInfoUI | 600 |
| Layer2 | 700 |
| GoldFlyLayer | 800 |
| TransitionMask | 1000 |

按界面功能选择分层：首页和玩法页使用 LobbyScene 或 GameScene；常规弹窗、结算和 Toast 使用 Layer2。Layer1 仅供玩家信息（PlayerInfo）相关弹窗使用，当前没有这类弹窗。PlayerInfoUI 用于玩家信息本体，与 Layer1 的弹窗用途分开。

| 分层 | 面板 |
| --- | --- |
| LobbyScene | GlitterHomePanel、GlitterGalleryPanelController |
| GameScene | GlitterGameplayPanel、GlitterFloatingHintPanel |
| Layer1 | 当前无面板，仅预留给 PlayerInfo 相关弹窗 |
| PlayerInfoUI | PlayerInfoUI |
| Layer2 | GlitterCompletionPanel、GlitterArtworkDetailPanel、GlitterSettingsPanel、GlitterSkinPickerPanel、GlitterToolPurchasePanel、GlitterToolReceiptPanel、GlitterToolUnlockedPanel、GlitterToastPanel、GlitterCompletionFireworksPanel |
| GoldFlyLayer | GlitterGoldFlightPanel |

Toast 和完成烟花虽然位于 Layer2，仍不阻塞玩法输入。FloatingHint 是玩法内的奖励入口，保留在 GameScene，弹窗打开时暂停并隐藏；金币飞行动画使用 GoldFlyLayer，以显示在常规弹窗上方。

`Assets/Resources/UI/Panel` 保存 15 个可独立打开的页面、弹窗和覆盖界面，文件名与具体控制器的 PanelKey 一致（例如 `GlitterHomePanel.prefab`），由框架的 `Resources.Load("UI/Panel/" + key)` 加载。`Owned` 保存 8 个玩法页拥有的教程与特效预制体，它们以嵌套预制体组成 Gameplay，由玩法页管理。所有控件引用直接保存在各自的预制体里。

首页、玩法页和结算共用 `PlayerInfoUI` 的金币栏，余额只由钱包变更事件刷新。金币子 Canvas 默认排序为 610。过关展示完成大图和结算飞币前隐藏 `PlayerInfoUI`，飞币开始时再显示并提至 750；正常飞完保持 750，到下一关或离开结算时恢复 610，中途取消飞币则恢复 610。花金币购买道具期间同样提至 750，完成或取消后恢复 610。金币飞行动画保持 800。结算前冻结显示余额，到达事件只累加演出数字，结束或取消后与真实钱包对齐；不在逐帧回调中轮询钱包。首页将 `CoinBalance` 挂到 `point1`，其他页面挂到 `point2`，代码只切换父物体并将本地坐标归零；位置、尺寸和锚点仍由预制体配置，运行时不重新设置。安全区域由用户调整 `Root`。

`GlitterGameManager` 和 `GlitterGameSession` 负责业务状态、填色提交与到达确认、道具库存、设置、奖励事务及存档，没有页面或 UGUI 控件字段。页面只维护自己的显示状态，不直接写玩家档案。

界面之间通过语义请求和数据交互。例如 Gallery 请求打开一件作品，Detail 自己管理详情控件；Completion 提供奖励源坐标，PlayerInfoUI 提供金币终点，Flow 组合飞行请求，GoldFly 返回到达事件。页面之间不保存彼此的组件或 Transform。

`Assets/Scripts/Manager` 的 UIManager、UIBase 是框架入口。打开界面直接调用 `UIManager.Instance.OpenUI<T>(data)`，预制体走默认 Resources 路径。`GlitterUIFlow` 位于 UIManager 节点，负责界面路由和转发业务命令。首次打开时传入对应页面数据，不修补控件字段。没有反射引用回填、字段路径配置表或原来的 GlitterApp。

所有按钮动作由所属面板或视图脚本直接绑定事件，在对应生命周期解绑，重复打开不会叠加监听。场景和预制体的 Button `On Click()` 列表保持为空；遮罩点击、分享请求等按钮转发事件也不保存 Inspector 持久监听。

所有界面直接按 1080 × 1920 布局，并挂在对应的场景分层下。不存在额外的 ContentSpace、逻辑坐标兼容组件或整体 1.5 倍缩放。控件坐标转换使用本地 RectTransform 和 Canvas 绑定的主相机。

Device Simulator 在编辑器中通过公开的触摸事件接入 `GlitterTouchInput`，按原始顺序保留每次按下和抬起。EventSystem 的临时输入适配器与棋盘、教程、色盘使用同一帧触摸快照，避免两套来源重复触发；切走模拟器时先取消手势。普通 Game 和真机继续读取 Unity Input。快速双击回归入口为 Verification → Simulator queued double tap (isolated profile)。

锚点按功能设置：顶部信息使用顶边锚点，底部操作区使用底边锚点，弹窗主卡片居中，背景、遮罩与可扩展视口使用拉伸；滚动内容和网格单元保留排布所需的左上原点。`GlitterUILayout` 仅把原布局坐标换算为实际父 RectTransform 下的 anchoredPosition 和尺寸，不修改控件锚点。安全区域由用户处理，本次未新增安全区策略。

验证入口：Glitter Pixel → Verification → Owned UI static / Owned UI runtime (isolated profile)。运行验证使用临时档案，结束后恢复原来的场景与存档入口。
