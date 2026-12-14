# unity_frame_demo

## 启动与资源

使用项目锁定的 Unity 2022.3 版本打开 Main 场景。AppEntrance 先显示 Resources 中的 LoadingView，随后初始化 YooAsset、配置、多语言、Model 和对象池，保留示例的登录和重试流程。加载页允许网络弹窗覆盖。

- 使用 Frame/Build GameRes 构建当前平台的加密资源包。保持采集地址 AddressByFolderAndFileName、偏移加密与运行时解密一致。
- 通过 GameAssets 管理动态资源和配置，按所属对象释放句柄。频繁使用的 Item 通过 CreateItem、ReleaseItem 或 ReleaseItems 管理。新增类型时核对 Item_类名 地址，在 PoolConfig.json 配置容量，在 GameAssets.Items 中选择需要预热的类型。
- 保持模板原有的示例资源和服务配置。派生项目应替换登录、广告、数据和资源地址，并检查目标平台的打包配置。

## 扩展界面

1. 在 GameRes/Prefabs/UI 创建继承 ViewBase 的界面，配套维护 ViewPath 和 ViewId。全屏页使用 Layer 和 SafeArea，二级页使用 Panel，弹窗使用 PopUp 和 content，通用提示使用 MsgTip。启动资源放在 Resources。
2. 仅给脚本使用的节点添加生成器支持的前缀。用 Assets/Editor/UIBindCodeGenerator 生成并绑定，保存重载后检查。自定义逻辑放在生成区外。
3. 界面发 GameEvent，ViewRouter 负责路由和构造 ViewContextData，界面在 OnShowView 初始化。业务监听可以继承 MessageBehaviour，从 ModelMgr.Instance 取得模型。数据变更后发消息按需刷新。
4. 静态文案使用 LanguageConfig，动态文案由业务在刷新时赋值。对象回收时清理监听、动画和异步请求状态。
