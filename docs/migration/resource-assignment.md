# Resource assignment / 资源分配

Open `/scenarios/assignment?culture=en-US` on either Demo Catalog host. Prefix the route with the application's base path when it is hosted in a subdirectory. The **Copy Razor** button provides the same component used by the live example. Paste it into `ResourceAssignmentForm.razor` in an interactive Blazor app configured with `AddBzsBlazor()`. Load `_content/Bzs.Blazor/bzs.blazor.css` and the app's generated `*.styles.css` bundle so the library's scoped styles apply. Edit `Destinations`, `Routes`, `RecordsPerList` and `MaximumAttachmentBytes` to adapt the sample.

1. Open **Destination** with Enter. Expand **Operations** and **Field sites** with the Right Arrow key. Move to **Riverside** and press Enter. The field shows the path and returns focus to the trigger.
2. Under **Delivery filters**, choose **East**, **Planning**, **Pavilion**. Turn on **Pause West lookup**, then select **West**. The dependent choices are unavailable while the last accepted path remains visible. Switch to **North**, **Logistics**, **Depot**. Turn the pause off and check that the West response leaves the North options intact.
3. Enter a tag or choose a suggestion with the arrow keys and Enter. Remove a tag with its **Remove** button. Use Space to select `R-001` in the available records, End to reach `R-080`, then Space again. Turn on **Decline next transfer** and activate **Move to chosen**. The result is announced and both selections remain. Activate the move again to transfer both IDs.
4. Open the attachment picker with Enter or drop a text file on the zone. Attempt an unsupported file or a `.txt` file larger than 1,024 bytes to see the field error. Select a valid `.txt` file to recover. Submit and expand **Record IDs** to inspect the exact assigned membership. The result also shows the destination key, ordered filter keys, tags, and attachment name and byte count.

`BzsTreeSelect`, `BzsCascader`, `BzsTagInput`, and `BzsFileUpload` bind through the form's `EditContext`. The options provider receives the selected prefix and a cancellation token. The local West example deliberately finishes after being superseded so the stale response is observable. The parent accepts a `BzsTransfer` request by adopting `TargetKeysChanged`. Declining the request preserves the draft keys and lets the user retry. The submitted snapshot stays visible until a subsequent valid submission. File selections stay in the current component and the example displays browser-provided metadata.

在任一演示宿主中打开 `/scenarios/assignment?culture=zh-Hans`。如果应用部署在子目录中，请保留该宿主的基路径。点击 **复制 Razor** 可获得演示所用的完整组件。将它放入已调用 `AddBzsBlazor()` 的交互式 Blazor 应用，并加载核心样式表和应用生成的 `*.styles.css`。示例中的树节点、交付路径、记录数和附件大小上限均可调整。

1. 在 **目标位置** 按 Enter，使用右方向键展开 **运营部** 和 **外勤站点**，移动到 **河畔站** 后按 Enter 确认。字段显示完整路径，并将焦点送回触发按钮。
2. 依次选择 **东部**、**规划组** 和 **展馆**。勾选 **暂停西部查询** 并选择 **西部**。查询期间下级选项不可用，已接受路径仍可查看。切换到 **北部**、**后勤组**、**仓库** 后取消勾选，西部查询返回时北部选项保持有效。
3. 输入标签或用方向键和 Enter 选择建议，再用 **移除** 按钮删除标签。在可用记录中用空格选中 `R-001`，按 End 后再用空格选中 `R-080`。勾选 **拒绝下次转移** 后按 **移至已选**，即可听到结果并保留选择。再次按该按钮即可转移两个标识。
4. 在附件字段按 Enter 或向拖放区放入文本文件。尝试其他类型的文件或超过 1,024 字节的 `.txt` 文件后，重新选取符合要求的文件。接受分配并展开 **记录标识**，可以逐项核对分配结果。结果同时显示目标标识、筛选键、标签、附件名称和字节数。
