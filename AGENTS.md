# AGENTS.md

本文件适用于 MajdataNet.Client 仓库及其所有子目录。子目录有自己的 `AGENTS.md` 时，在该目录内优先遵循更具体的规则。

## 项目概览

MajdataNet.Client 是 MajdataNET 的独立 C# HTTP 客户端，供 MajdataPlay 和其他 .NET 应用使用。程序集名、NuGet 包 ID 和根命名空间均为 `MajdataNet.Client`。

- 使用 **.NET 10 SDK** 开发。[客户端库](src/MajdataNet.Client/MajdataNet.Client.csproj) 面向 `netstandard2.1`，[xUnit 测试](tests/MajdataNet.Client.Tests/MajdataNet.Client.Tests.csproj) 面向 `net10.0`。使用新 API 前确认库的目标框架支持它。共享编译选项见 [Directory.Build.props](Directory.Build.props)。
- [MajdataNet.Client.slnx](MajdataNet.Client.slnx) 和各 `.csproj` 是受版本控制的工程文件，直接用 `dotnet` 维护。构建 SDK 无需 Unity、游戏仓库、服务端源码或数据库。
- 保持库与宿主解耦。不要引用 UnityEngine、MajdataPlay、UniTask、ASP.NET Core、MongoDB 或后端程序集。测试项目可以使用 ASP.NET Core 启动本地回环服务。

## 开始工作

1. 在 SDK 根目录运行 `git status --short`。保留用户已有改动，不覆盖、回退、格式化或清理无关文件。
2. 阅读 [README.md](README.md)、目标目录的说明、相邻实现和测试。用 `rg` 查找调用方、模型、序列化声明和路由。只改本次任务需要的内容，优先保证可读性和可维护性。
3. 不手改或提交 `bin/`、`obj/`、`TestResults/`、`artifacts/`、IDE 缓存、生成的 C# 文件、DLL、NuGet 包或本地配置。未经任务要求，不升级依赖、变更目标框架或调整包版本。
4. 日志、测试数据、示例与提交中不得出现真实账号凭据、Cookie、令牌、验证码、授权链接、邀请票据、私信正文或其他个人数据。

## 仓库结构

| 位置 | 职责 |
| --- | --- |
| [src/MajdataNet.Client](src/MajdataNet.Client) | SDK 项目、入口 `MajdataNetClient`、各领域 `*Api`、结果与错误类型、下载资源 |
| [Models](src/MajdataNet.Client/Models) | 公开请求、查询、响应模型和协议枚举，命名空间为 `MajdataNet.Client.Models` |
| [Internal](src/MajdataNet.Client/Internal) | HTTP 传输、参数编码、错误解析、JSON 源生成、上传和仅在协议内部使用的模型 |
| [tests/MajdataNet.Client.Tests](tests/MajdataNet.Client.Tests) | 按业务和协议行为组织的 xUnit 测试 |
| [Support](tests/MajdataNet.Client.Tests/Support) | `TestSession`、`RecordingHandler`、`RecordedRequest` 和合成样例 |

## 新增或修改 API

1. 先查 README 的 [Operation map](README.md#operation-map)。按 **HTTP 方法和相对路由模板** 识别接口，同一接口的 C# 重载只计一次。检查游戏端兼容性时，可对照 MajdataPlay 的 `Assets/Scripts/Misc/Net/Online.*.cs`。
2. 能访问 `mmfcapi` 时，遵循其仓库规则，对照 `docs/API.md`、控制器和 `src/WebApplication2.Tests/Api/RestApiContractTests.cs` 的 `ExpectedEndpoints`。区分现行、已弃用和已移除接口。文档与实际响应有差异时，核对行为测试并记录依据。按 HTTP 契约独立实现，禁止复制闭源代码或读取 `appsettings*.json` 等敏感配置。
3. 优先扩展现有 `*Api`。新增分组时在 [MajdataNetClient.cs](src/MajdataNet.Client/MajdataNetClient.cs) 注册。`admin/` 路由归入 `AdminApi` 的对应子组。复用已有传输通道。保留公开签名、参数名、默认值和已有重载的行为。
4. 确认 HTTP 方法、路径大小写、查询参数、分页起点、请求体格式、成功状态码、响应头和错误体。区分 JSON、表单、multipart、纯文本、空响应和下载流。PATCH 使用 `ApiTransport.PatchMethod`，避免 Unity IL2CPP 上的 `HttpMethod.Patch` 兼容性问题。
5. 同步补齐模型、序列化契约、测试、英文 XML 文档和 README 接口清单。协议或默认行为变化时更新对应使用示例。涉及 MajdataPlay 端用户行为变化时，再按其仓库规则同步 MajdataDocs。

## JSON 与协议模型

- 统一使用 **System.Text.Json 源生成**。在 [ProtocolJsonContext.cs](src/MajdataNet.Client/Internal/ProtocolJsonContext.cs) 登记实际读写的根类型，包括数组、集合及包装对象。保留 `Metadata` 模式、camelCase 和可空性检查。
- 通过 `ProtocolJsonContext.Default` 取得 `JsonTypeInfo<T>`，交给 `ApiJson.Content`、`ApiJson.Read` 或 `ApiTransport` 的类型化方法。禁止引入 Newtonsoft.Json、依靠反射回退或为通过测试打开默认反射。
- 按服务端契约保留字段拼写、大小写、枚举表示、数字精度和时间格式。特殊字段用 `JsonPropertyName` 显式映射，例如 `songHashs`、`remoteIP`。仅对协议保证必有的响应字段使用 `JsonRequired`。字符串枚举沿用 `JsonStringEnumConverter<TEnum>`，不要全局改变数字枚举的格式。
- 部分更新要分别处理字段缺失、`null`、空字符串、空数组、`false` 和 `0`。例如 `CollectionUpdate.Items` 为 `null` 时保留原列表，空数组表示清空。不要全局忽略默认值。
- `SettingsApi` 直接传输原始 UTF-8 JSON 文本，保存时按字节数检查 `MaxDocumentBytes`，避免二次序列化。`ErrorReader` 可使用 `JsonDocument` 处理不同结构的错误响应。

## HTTP、会话与资源所有权

- 使用 `ApiTransport` 发送相对路径，保留 `ApiRoot` 中的反向代理前缀。路径段用 `ApiInput.Segment`，查询参数用 `QueryString`。传入原始值并仅编码一次，保留重复查询键及 Base64 中的特殊字符。
- 每个独立会话使用自己的客户端和 Cookie 容器。`RecommendationsApi` 使用后台通道，未指定时复用前台通道。同一账号的前后台通道应共享 Cookie 容器。SDK 只释放自己创建的 `HttpClient`，释放时不隐式登出。
- 登录凭据按调用方提供的协议值发送。邀请和转让使用当前会话取得的防伪 Cookie 与令牌，通过 `InvitationRequests` 只给对应请求设置 `RequestVerificationToken`，不得写入共享默认请求头。
- 参数错误在发送前抛出。异步方法使用 `Task` 并传递末尾的 `CancellationToken`，库内等待使用 `ConfigureAwait(false)`。调用方取消须传播 `OperationCanceledException`，不要转为普通失败或超时。
- 有响应值时返回 `ApiResult<T>`，无响应值时返回 `ApiResult`。只接受约定的成功状态码，保留 `StatusCode`、`Location`、`RetryAfter` 和字段错误。`ApiError.Code` 须区分缺失、零值和未知业务码。通过 `ErrorReader` 区分 HTTP、传输、超时和响应格式错误。
- 按真实副作用设置 `mayChangeState`。批量查询的 POST 可为只读，领取机台授权的 GET 会消耗授权。写请求响应丢失时保留 `OutcomeUnknown`。不要自动重试、重交成绩或自动回退旧接口。成绩兼容性由调用方通过 `ScoresApi.IsLevelRouteUnsupported` 判断。
- 上传通过 `UploadFile` 和 `UploadContent` 从当前位置读取，成功、失败或取消后都不得关闭调用方的流。下载使用 `ResponseHeadersRead`，由调用方释放 `ResourceDownload`。缓存、持久化和文件校验由宿主负责。
- 由 `FilesApi` 处理下载重定向。注入的处理器应关闭自动重定向。每次跳转用匿名下载通道发起新请求，保留 Range 和首个响应的摘要，不转发 Cookie、授权头或防伪令牌。

## C# 约定

- 遵循 [.editorconfig](.editorconfig) 和 [.gitattributes](.gitattributes)。C# 文件使用 4 空格、CRLF、块级命名空间和命名空间外的 `using`。使用花括号，避免单行语句。项目和解决方案文件使用 LF。
- 每个手写 C# 文件添加 `#nullable enable`。保持 C# 12，禁用隐式 `using`，将警告视为错误。局部变量优先使用 `var`。
- 每个文件只定义一个类型。仅在源生成等确有需要时使用 `partial`。较多的请求参数用查询或请求模型聚合。
- 类型、方法、属性和常量使用 PascalCase，接口以 `I` 开头，类型参数以 `T` 开头。局部变量和参数使用 camelCase，私有实例字段使用 `_camelCase`，私有静态字段使用 `s_camelCase`。保持命名空间与目录一致。
- 所有手写类型和成员均写英文 XML 文档，说明用途、参数、返回值和可能抛出的异常。涉及资源时写清所有权与释放责任。

## 测试与验证

新增行为和修复缺陷时，在最接近的测试类中补充用例。用 `TestSession` 和 `RecordingHandler` 检查请求方法、包含代理前缀的路径、查询、头、媒体类型和请求体。用 `RecordedRequest.AssertJson` 比较 JSON 结构。按风险补充失败状态、异常响应、取消、重复请求及流生命周期测试。

Cookie 隔离、表单绑定、并发防伪令牌和匿名重定向等行为参考 `CookieSessionTests` 与 `WorkflowLoopbackTests`。默认测试使用合成数据、内存处理器或本地回环服务，不访问生产服务、不发送真实邮件或消息。保持测试项目的 `JsonSerializerIsReflectionEnabledByDefault` 为 `false`。

在 SDK 根目录执行下列命令验证代码改动。

```sh
dotnet restore MajdataNet.Client.slnx
dotnet build MajdataNet.Client.slnx -c Release --no-restore
dotnet test MajdataNet.Client.slnx -c Release --no-build
```

需要检查格式或验证打包时，在上述构建后按需执行。

```sh
dotnet format MajdataNet.Client.slnx --no-restore --severity warn --verify-no-changes
dotnet pack src/MajdataNet.Client/MajdataNet.Client.csproj -c Release --no-build -o artifacts
```

- 修改公开接口、依赖或打包配置时，检查包内的 `lib/netstandard2.1/`、XML 文档、英文 README 和 LICENSE。有上一版本包时，可使用 APICompat 对照检查并在独立消费项目验证。
- 涉及 Unity、AOT、裁剪或运行时依赖时，按 README 的 [Unity](README.md#unity) 一节在隔离工程验证预编译 DLL。注意 Mono High 的链接参数与干净构建要求。不要改动游戏项目设置来掩盖 SDK 兼容性问题。
- 纯文档修改核对链接、命令和配置即可。报告时区分 .NET 测试、Unity Editor、Mono、IL2CPP、目标平台实机和真实服务联调，未运行的相关检查注明原因。

## Git 提交规范

- 提交主题、正文和 footer 全部使用英文。采用 Conventional Commits 1.0.0，格式为 `<type>(<scope>): <subject>`。可省略 scope，使用时写小写模块名。
- 允许的类型为 `feat`、`fix`、`refactor`、`perf`、`test`、`docs`、`build`、`ci`、`chore`、`revert`。主题用祈使语气，小写开头，结尾不加句号，整行不超过 72 字符，建议控制在 50 字符内。避免 `update`、`fix bug`、`WIP` 等含糊主题。
- 正文与主题空一行，简述动机、行为与兼容性影响，每行不超过 72 字符。按需使用 `Fixes: #123` 或 `Refs: #456`。破坏性变更在冒号前加 `!`，并写明 `BREAKING CHANGE: <description>`。
- 一个提交只包含一个逻辑变更，行为修改与对应测试放在一起。提交前检查 `git diff --cached` 和 `git diff --cached --check`。不得将 AI 工具列为共同作者。按用户授权范围分别执行提交、推送和发布。未经明确要求，不执行 amend、rebase、强制推送或其他历史改写。

```text
fix(files): preserve range headers across redirects

Keep resumed downloads at the requested offset while sending
redirected requests through the anonymous client.
```

## 许可与完成标准

- 遵循根目录 [LICENSE](LICENSE) 的 GPLv3 许可，保留版权和第三方许可声明。分发 SDK 或衍生作品时，以 GPLv3 公开完整对应源码，并随分发物提供源码或获取途径。不得协助闭源再分发、隐藏来源或规避许可义务。
- MajdataPlay 的 xxlb（小小蓝白）形象、模型、美术与语音为 All Rights Reserved。不得将其用于 SDK、示例、测试、分发包或生成式 AI 输入。
- 完成前检查 `git diff --check`、`git status --short` 和最终差异，包括新增文件。确认没有无关改动、生成物或敏感信息。最终说明列出修改内容、验证命令、结果和仍存在的限制。
