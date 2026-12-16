# Nhật ký kiểm chứng · 17/12/2026

Chạy từ thư mục dự án sau khi build và import. `godot` là tên thay thế cho đường dẫn Godot .NET console.

```powershell
dotnet test tests/BattleTank.Core.Tests/BattleTank.Core.Tests.csproj
godot --headless res://tests/godot/checkpoint.tscn
godot --headless --script res://tests/godot/arenas.gd
godot --headless --fixed-fps 60 --script res://tests/godot/enemy_pacing.gd
```

xUnit đạt **81/81 lượt**. Phân theo lớp test, có 15 UnitTests, 14 GameplayTests, 8 BoundaryTests, 6 CheckpointTests, 6 IntegrationAndRegressionTests, 8 StorageRegressionTests, 10 WorldStorageTests, 5 ContractTests, 5 PlayerChaserTests và 4 EnemyRecoveryTests. Các bộ tham số được tính riêng. Ca FakeInputProvider cũ chỉ thử đối tượng giả. GameplayTests kiểm tra PlayerControls dùng trong game. Không quy toàn bộ số lượt thành unit test độc lập.

| UC | Phân vùng và biên | Bằng chứng |
|---|---|---|
|01–02|Vai hợp lệ và null, chạm mép và giao nhau, góc cuối tia và ngoài tia|UnitTests, BoundaryTests|
|03–04|HP bằng 0, đầy máu, căn cứ bị phá, bốn loại thính|BoundaryTests, checkpoint.tscn|
|05|10 đợt, vị trí sinh, sông, nhịp bắn|arenas.gd và enemy_pacing.gd đạt. Đợt 9 với 8 lính, đỉnh 4 phát trong cửa sổ 11 tick|
|06|Hết hàng đợi nhưng còn địch và ngược lại, hạ boss|BoundaryTests, CheckpointTests|
|07|JSON hợp lệ, lỗi cú pháp, phần tử null, nghỉ giữa đợt|CheckpointTests, StorageRegressionTests và checkpoint.tscn đạt với mốc 0, 4, 5, 10|
|08|Đồng điểm tại hạng 10, hai kho điểm tách biệt|BoundaryTests và IntegrationAndRegressionTests|

**Thử cài lỗi trên bản 60 lượt trước PR #1**. Trong bản sao riêng thay đồng thời biên X của AABB từ `<` thành `<=` và điều kiện phát sự kiện chết từ `<= 0` thành `< 0`. Hai test TouchingEdgesAreNotAabbOverlap và ExactLethalHitEmitsOneDeathEvenAfterSecondContact thất bại, 58 ca còn lại đạt. Bản chính giữ nguyên. Đây là thử nghiệm tự động, mỗi người vẫn cần tự trình diễn debugger.

## Nhật ký lỗi

| ID | UC | Tái hiện | Sai lệch | Sửa | Kiểm tra lại |
|---|---|---|---|---|---|
|B01|04|Bốn va chạm cùng khung khi phá hòm|Sinh nhiều vật phẩm|Chặn mở hòm lặp|CheckpointSmoke kiểm tra một vật phẩm|
|B02|07|Lưu lúc boss còn sống rồi tải|Mất boss|Lưu boss riêng và hoãn phục hồi scene|CheckpointSmoke 5, 10|
|B03|06–07|Tải giữa hai đợt|Tính lại điểm đợt trước|Phân biệt trạng thái nghỉ|IntermissionResumesBeforeNextWave|
|B04|05|Đổi khoảng sinh trong dữ liệu đợt|Có chỗ dùng giá trị cố định|Ưu tiên cấu hình từng đợt|IntervalUsesLevelOrFallback|
|B05|07|Lưu địch đã mất máu|HP tối đa sai khi tải|Tách HP hiện tại và tối đa|BossAndEnemyKeepSeparateCurrentAndMaxHealth|
|B06|04–07|Phá gạch bảo vệ rồi lưu|Tải lại tự đầy gạch|Ghi các ô đã mất|CheckpointSmoke và arenas.gd|
|B07|05|Tạo sân có sông gần người chơi|Xóa nhầm ô nước|Giới hạn dọn ô|arenas.gd|

B01–B07 thuộc nhật ký trước PR #1. Chưa xác định riêng commit sửa từng lỗi. Các mã dưới đây truy vết riêng các thay đổi đã xác định được. Khi chơi thử, ghi người kiểm tra, bản build, thực tế, đạt hoặc trượt và liên kết bằng chứng.

| ID | Tái hiện | Nguyên nhân | Commit | Kiểm thử | Kết quả |
|---|---|---|---|---|---|
| B08 | Người chơi gục chạm vật phẩm không hồi máu | Thiếu điều kiện loại thưởng khi người nhận đang gục | cd23693 | CheckSupplies | Đạt |
| B09 | Nạp bản lưu chứa thông tin thực thể sai | Thiếu kiểm tra một số trường lồng nhau | cd23693 | InconsistentCheckpointIsRejected | Đạt |
| B10 | Địch kẹt góc khi vẫn có lối rẽ | Chọn lại ngẫu nhiên có thể dẫn đến quay đầu liên tục | afe1025, 7c51be0 | TC75–78 và mobility.gd | Đạt trong lần chạy này |

### Ba lỗi hồi quy sau bản 74cfc35

Ba ca dưới đây được mở rộng trong bộ 78 ca. Trước khi sửa, 75 ca đạt và 3 ca thất bại. Sau khi sửa, cả 78 ca đạt. Godot đã ghi và đọc lại trạng thái đợt 5 ở hai tiến trình riêng.

| ID | Tái hiện | Nguyên nhân | Thay đổi | Kiểm thử | Kết quả |
|---|---|---|---|---|---|
| B11 | Gọi đánh giá thua sau khi thắng hoặc theo thứ tự ngược lại | Chưa khóa kết quả cuối | 9adbe03 giữ kết quả được xác nhận đầu tiên đến trận mới | TC35 | Đạt |
| B12 | Làm hỏng JSON chính, mở .bak rồi lưu tiếp | Xoay tệp hỏng thành bản dự phòng | 795d3ba giữ bản tốt đến khi tệp chính đọc được | TC65 | Đạt |
| B13 | Thay tọa độ hoặc bộ đếm trong JSON bằng 1e999 | Chuyển số sang float hoặc double có thể tạo vô cực | JsonSaveStorage kiểm tra số hữu hạn khi đọc | TC36 | Đạt |

## Chơi chéo · 15 ca chưa có biên bản thủ công

TV2 kiểm tra 01–08, TV1 kiểm tra 09–15 theo phân công đề xuất.

| Ca | Thao tác | Kỳ vọng |
|---|---|---|
|01|Chọn Sniper đơn|P2 vắng mặt|
|02|Đảo vai trong co-op|Phím giữ đúng người|
|03|Dùng kỹ năng trước rồi sau đầy nộ|Chỉ lần đủ nộ kích hoạt|
|04|Cho một người gục rồi cứu|Trở lại trận, HUD đúng|
|05|Nhặt dấu cộng gần đầy HP|Không vượt tối đa|
|06|Nhặt sét|Cộng nộ đúng giới hạn|
|07|Phá 10 gạch bảo vệ rồi nhặt sửa|Còn thiếu 2 gạch|
|08|Nhặt tím và chờ hơn 6 giây|Tốc độ trở lại bình thường|
|09|Chơi đơn qua 10 đợt|Thắng sau địch cuối|
|10|Chơi đôi qua 10 đợt|Cả hai cùng tới màn kết quả|
|11|Để căn cứ bị phá|Thua và chơi lại được|
|12|Tắt âm, thoát, mở lại|Giữ tùy chọn|
|13|Lưu đợt 5, thoát hẳn, tải|Đúng boss và HP|
|14|Tải slot lỗi trong bản thử riêng|Báo lỗi, không sập|
|15|Kết thúc nhiều trận có điểm bằng nhau|Ưu tiên wave cao, tối đa 10 dòng|


## Kiểm tra lưu và mở lại bằng hai tiến trình

Chạy lần lượt hai lệnh dưới đây. Tệp thử nằm trong .godot, độc lập với slot của người chơi.

```powershell
godot --headless res://tests/godot/checkpoint.tscn -- --write-world
godot --headless res://tests/godot/checkpoint.tscn -- --read-world
godot --audio-driver Dummy --script res://tests/godot/performance.gd
```

Cả hai tiến trình đã đạt. Lần đầu dựng tình huống đợt 5, xóa một gạch ngoài khu bảo vệ, thêm một hòm, một vật phẩm và một viên đạn đang di chuyển, ghi JSON rồi thoát. Lần hai đọc file và kiểm tra trạng thái sau khi nạp. Bài thử so các trường vật phẩm, đạn, địch và boss cùng ô gạch. Cần chơi thử đường lưu từ giao diện, cả hai vai và các thời điểm khác nhau.

## Đo hiệu năng

Godot 4.7.2 .NET chạy đồ họa Windows với cửa sổ ẩn, âm thanh giả, không áp tốc độ khung hình mô phỏng. Tải và giải phóng scene 20 lần. Lần cuối đo đợt 9 trong 10 giây, tạo sẵn 8 lính và tắt xử lý chuyển đợt của manager. Trung bình 60,0 FPS, phân vị 95 thời gian khung hình 25,884 ms. Số node trong cây sau mỗi vòng bằng 1. Bộ nhớ tĩnh Godot báo 77.523.117 byte sau vòng đầu và 77.655.409 byte sau vòng cuối. Chênh 132.292 byte. Phép đo không bao gồm toàn bộ RAM hệ điều hành, chưa loại trừ rò rỉ dài hạn và không kiểm tra FPS khi thắng thua.

## Phạm vi ôn tập và đối tượng giả

- TV1 dùng FakeInputProvider và BlockedInput để kiểm tra tách lệnh P1/P2, chặn thao tác khi đang hồi chiêu, chuẩn hóa hướng. Đối chiếu thêm dữ liệu TV2 qua InMemorySaveStorage tại CoopRevivalAndWaveResumeTogether.
- TV2 dùng InMemorySaveStorage và FailingScores để kiểm tra bản dự phòng và điều kiện không được ghi đè bảng điểm khi đọc lỗi. Khi ôn chéo, chạy lại test lệnh người chơi của TV1 rồi giải thích ảnh hưởng lên trạng thái đợt.
- Ba điểm nối cần mở trong IDE gồm CoopRevivalAndWaveResumeTogether, RestoredScoreContinuesIntoLeaderboard và kiểm tra đợt 5 trong CheckpointSmoke.CheckWorld. Các fake bộ nhớ không thay thế test ghi đĩa.
- Các mã TC dưới đây là đường dẫn ôn tập đề xuất. Hai thành viên cần đối chiếu tác giả thật và gắn minh chứng trước khi nộp.

## Ma trận xUnit

EP là phân vùng, BVA là kiểm tra biên và STATE là chuyển trạng thái. Các mã cùng tên phương thức có dữ liệu đầu vào khác nhau khi chạy theo tham số.

| Mã | Phạm vi | UC | Kỹ thuật | Phương thức và dữ liệu | Kết quả |
|---|---|---|---|---|---|
|TC01|TV1|02|BVA|`BoundaryTests.BeamIncludesFarCornerButExcludesOutsideAndBehind`|PASS|
|TC02|TV1|04|BVA|`BoundaryTests.DestroyedBaseCannotBeRepaired`|PASS|
|TC03|TV1|04|BVA|`BoundaryTests.ExactLethalHitEmitsOneDeathEvenAfterSecondContact`|PASS|
|TC04|TV2|06|BVA|`BoundaryTests.FinalWaveWaitsForQueueAndLiveEnemies`|PASS|
|TC05|TV2|07|STATE|`BoundaryTests.IntermissionCannotBeResumedBeforePause`|PASS|
|TC06|TV2|08|BVA|`BoundaryTests.LeaderboardResolvesTieByWaveAtCutoff`|PASS|
|TC07|TV1|02|BVA|`BoundaryTests.TouchingEdgesAreNotAabbOverlap`|PASS|
|TC08|TV2|08|EP|`BoundaryTests.TwoLeaderboardsShareStorageWithoutMixingSlots`|PASS|
|TC09|TV2|07|STATE|`CheckpointTests.BossAndEnemyKeepSeparateCurrentAndMaxHealth(wave: 10)`|PASS|
|TC10|TV2|07|STATE|`CheckpointTests.BossAndEnemyKeepSeparateCurrentAndMaxHealth(wave: 5)`|PASS|
|TC11|TV2|07|STATE|`CheckpointTests.IntermissionResumesBeforeNextWave(wave: 0)`|PASS|
|TC12|TV2|07|STATE|`CheckpointTests.IntermissionResumesBeforeNextWave(wave: 5)`|PASS|
|TC13|TV2|05|EP|`CheckpointTests.IntervalUsesLevelOrFallback`|PASS|
|TC14|TV2|07|STATE|`CheckpointTests.LegacyEmptyWaveDoesNotSkipLiveBoss`|PASS|
|TC15|TV1|03,07|STATE|`ContractTests.CoopRevivalAndWaveResumeTogether`|PASS|
|TC16|TV1|02|EP|`ContractTests.DisabledActionsDoNotConsumeInput`|PASS|
|TC17|TV2|07|STATE|`ContractTests.PreviousSlotIsExplicitAndIndependent`|PASS|
|TC18|TV2|08|STATE|`ContractTests.ReadFailureCannotOverwriteRankings`|PASS|
|TC19|TV2|08|STATE|`ContractTests.RestoredScoreContinuesIntoLeaderboard`|PASS|
|TC20|TV2|05|EP|`GameplayTests.AllStrategiesHonorTheOnlyFreeDirectionWithoutPlayer`|PASS|
|TC21|TV1|02|BVA|`GameplayTests.CooldownAndSkillReadinessGateCommands`|PASS|
|TC22|TV1|02|BVA|`GameplayTests.DiagonalAimHasUnitLength`|PASS|
|TC23|TV1|02|EP|`GameplayTests.MovementAndActionsStayWithTheirPlayer`|PASS|
|TC24|TV2|05|BVA|`GameplayTests.PartialGridRowIsRejected`|PASS|
|TC25|TV2|05|BVA|`GameplayTests.RegionTieIsStableAndIgnoresDiagonalContact`|PASS|
|TC26|TV1|02|BVA|`GameplayTests.RestoredFlightKeepsRemainingRange`|PASS|
|TC27|TV2|05|EP|`GameplayTests.SealedMapHasNoCandidates`|PASS|
|TC28|TV2|05|BVA|`GameplayTests.SentinelChangesBehaviourAtBoundary`|PASS|
|TC29|TV2|05|BVA|`GameplayTests.SpawnSearchCannotWrapAcrossRows`|PASS|
|TC30|TV2|05|EP|`IntegrationAndRegressionTests.JsonConfigLoader_InvalidLevels_ThrowsInvalidLevelDataException`|PASS|
|TC31|TV2|07|EP|`IntegrationAndRegressionTests.JsonSaveStorage_CorruptJson_ThrowsSaveCorruptedException`|PASS|
|TC32|TV2|08|EP|`IntegrationAndRegressionTests.JsonSaveStorage_HighScores_SortsTopDescending`|PASS|
|TC33|TV2|07|STATE|`IntegrationAndRegressionTests.JsonSaveStorage_RoundTrip_RestoresFullGameState`|PASS|
|TC34|TV2|06|EP|`IntegrationAndRegressionTests.Observer_UnsubscribeOnDestroy_DoesNotThrowNullRef`|PASS|
|TC35|TV2|06|STATE|`IntegrationAndRegressionTests.RuleEngine_DefeatAndVictoryFlow_EvaluatesCorrectly`|PASS|
|TC36|TV1|03,07|STATE|`StorageRegressionTests.CoopTimersSurviveDiskRoundTrip`|PASS|
|TC37|TV2|07|EP|`StorageRegressionTests.InvalidNestedSaveFailsBeforeSceneReload(content: "{\"CurrentWave\":1,\"Players\":[{\"PlayerId\":1}],"···)`|PASS|
|TC38|TV2|07|EP|`StorageRegressionTests.InvalidNestedSaveFailsBeforeSceneReload(content: "{\"CurrentWave\":3,\"Players\":[null]}")`|PASS|
|TC39|TV2|07|EP|`StorageRegressionTests.InvalidNestedSaveFailsBeforeSceneReload(content: "{\"CurrentWave\":3,\"Players\":[{\"PlayerId\":1}],"···)`|PASS|
|TC40|TV1|01|EP|`StorageRegressionTests.NullRoleReportsDomainError`|PASS|
|TC41|TV2|05|EP|`UnitTests.AIStrategy_RuntimeSwap_ChangesMovementDecision`|PASS|
|TC42|TV1|02|BVA|`UnitTests.BulletCore_MaxRange_DeactivatesWhenExceeded`|PASS|
|TC43|TV1|02|BVA|`UnitTests.CollisionDetector_AABBAndBeamAndMapBounds_WorkAccurately`|PASS|
|TC44|TV2|05|EP|`UnitTests.EnemyAIFactory_Create_ReturnsExpectedStrategy(aiType: BaseHunter, expectedName: "BaseHunter")`|PASS|
|TC45|TV2|05|EP|`UnitTests.EnemyAIFactory_Create_ReturnsExpectedStrategy(aiType: Flanker, expectedName: "Flanker")`|PASS|
|TC46|TV2|05|EP|`UnitTests.EnemyAIFactory_Create_ReturnsExpectedStrategy(aiType: PlayerChaser, expectedName: "PlayerChaser")`|PASS|
|TC47|TV1|02|EP|`UnitTests.FakeInputProvider_StubsPlayerMovementAndActions`|PASS|
|TC48|TV1|02|EP|`UnitTests.ObjectPool_AcquireAndRelease_ReusesInstances`|PASS|
|TC49|TV1|03|STATE|`UnitTests.PlayerCore_CoopDowned_CanBeRevivedByHeal`|PASS|
|TC50|TV1|04|BVA|`UnitTests.PlayerCore_Heal_NeverExceedsMaxHp`|PASS|
|TC51|TV1|02|BVA|`UnitTests.PlayerCore_TakeDamage_ProtectsZeroHpInvariant`|PASS|
|TC52|TV1|02|EP|`UnitTests.PlayerCore_TankerSkill_GrantsInvincibility`|PASS|
|TC53|TV2|05|BVA|`UnitTests.RuleEngine_BeginOutOfRangeWave_ThrowsInvalidLevelDataException`|PASS|
|TC54|TV2|07|STATE|`UnitTests.RuleEngine_PauseAndResume_RestoresPreviousState`|PASS|
|TC55|TV2|07|STATE|`UnitTests.RuleEngine_PauseFromMenu_ThrowsInvalidGameStateException`|PASS|
|TC56|TV2|07|EP|`WorldStorageTests.RejectBrokenWorldBeforeEnteringScene(field: "brick")`|PASS|
|TC57|TV2|07|EP|`WorldStorageTests.RejectBrokenWorldBeforeEnteringScene(field: "flight")`|PASS|
|TC58|TV2|07|EP|`WorldStorageTests.RejectBrokenWorldBeforeEnteringScene(field: "missing")`|PASS|
|TC59|TV2|07|EP|`WorldStorageTests.RejectBrokenWorldBeforeEnteringScene(field: "supply")`|PASS|
|TC60|TV2|07|EP|`WorldStorageTests.SavingTwiceKeepsBothRevisions`|PASS|
|TC61|TV2|05|BVA|`GameplayTests.LargestRegionKeepsExactlyTheReachableCells(width: 1, grid: "11011101", expected: "00011100")`|PASS|
|TC62|TV2|05|BVA|`GameplayTests.LargestRegionKeepsExactlyTheReachableCells(width: 3, grid: "000010000", expected: "000010000")`|PASS|
|TC63|TV2|05|BVA|`GameplayTests.LargestRegionKeepsExactlyTheReachableCells(width: 4, grid: "1111000111111000", expected: "1111000111111000")`|PASS|
|TC64|TV2|05|BVA|`GameplayTests.LargestRegionKeepsExactlyTheReachableCells(width: 5, grid: "110110001100011", expected: "000110001100011")`|PASS|
|TC65|TV2|07|EP|`WorldStorageTests.CorruptPrimaryStillAllowsExplicitBackupRecovery`|PASS|
|TC66|TV2|07|EP|`WorldStorageTests.InconsistentCheckpointIsRejected(defect: "boss")`|PASS|
|TC67|TV2|07|EP|`WorldStorageTests.InconsistentCheckpointIsRejected(defect: "party")`|PASS|
|TC68|TV2|07|EP|`WorldStorageTests.InconsistentCheckpointIsRejected(defect: "role")`|PASS|
|TC69|TV2|07|EP|`WorldStorageTests.InconsistentCheckpointIsRejected(defect: "timer")`|PASS|
|TC70|TV2|05|BVA|`PlayerChaserTests.PlayerChaserChasesPlayerAt219Pixels`|PASS|
|TC71|TV2|05|BVA|`PlayerChaserTests.PlayerChaserChasesPlayerAt220Pixels`|PASS|
|TC72|TV2|05|BVA|`PlayerChaserTests.PlayerChaserReturnsToBaseAt221Pixels`|PASS|
|TC73|TV2|05|EP|`PlayerChaserTests.PlayerChaserReturnsToBaseWhenPlayerIsMissing`|PASS|
|TC74|TV2|05|EP|`PlayerChaserTests.PlayerChaserChoosesOnlyAvailableDirection`|PASS|
|TC75|TV2|05|EP|`EnemyRecoveryTests.RecoveryPrefersLeftOverReverse`|PASS|
|TC76|TV2|05|EP|`EnemyRecoveryTests.RecoveryPrefersRightOverReverse`|PASS|
|TC77|TV2|05|EP|`EnemyRecoveryTests.RecoveryReversesAtDeadEnd`|PASS|
|TC78|TV2|05|EP|`EnemyRecoveryTests.RecoveryChoosesHorizontalWhenBothSidesAreOpen`|PASS|
|TC79|TV1|01|BVA|`StorageRegressionTests.RejectOverflowingRoleStats` · speed = 1e50|PASS|
|TC80|TV1|01|BVA|`StorageRegressionTests.RejectOverflowingRoleStats` · shootCooldown = 1e999|PASS|
|TC81|TV2|05|BVA|`StorageRegressionTests.RejectOverflowingWaveInterval` · spawnInterval = 1e50|PASS|

## Kiểm tra bổ sung cho các issue 2–7

| Issue | Cách kiểm tra và kết quả | Giới hạn |
|---|---|---|
| #2 | Mỗi sân thử 4 loại lính trong 360 tick ở 60 Hz. Trước sửa có một lần đứng gần vị trí cũ 154 tick ở wave 3. Sau sửa, 3 lần chạy có thời gian chờ dài nhất lần lượt 71, 33 và 48 tick. | Vị trí ngẫu nhiên, tắt bắn. Ngưỡng cảnh báo là 120 tick trong bán kính 4 đơn vị. Cần quan sát thêm khi đông lính. |
| #3 | TC61–64 kiểm tra một ô, vùng tách biệt, hành lang hẹp và lưới một cột. arenas.gd báo 0 lỗi trong 10 đợt. | BFS chỉ kiểm tra vùng liên thông. |
| #4 | CheckBalance xác nhận số lính 10 đợt cả hai chế độ. HP hai boss là 42 và 112 khi chơi đơn, 60 và 160 khi chơi đôi. Kịch bản riêng gọi Die để kiểm tra chuyển đợt, cả hai tới Victory. Khi hai người cùng gục, trận chuyển sang GameOver. | Chưa đo khả năng thắng khi chơi thật. Giữ thông số cũ. |
| #5 | TC65–69 kiểm tra bản dự phòng và dữ liệu sai ID, vai, thời gian, boss. Hai tiến trình Godot ghi và đọc lại thành công. | Thử thêm nút tải với Shift trên máy thứ hai. |
| #6 | [Khi gục](UI/downed.png) và [khi đang cứu](UI/rescue.png). Ở 800 × 800, bảng giữa chiếm x từ 270 tới 526 và y từ 740 tới 790. Hai bảng người chơi kết thúc ở x 264 và bắt đầu ở x 536. | Kịch bản HUD đã thử F11 tại 1920 × 1080. Cần thử thêm các tỉ lệ khác. |
| #7 | CheckSupplies kiểm tra hòm bị chạm nhiều lần, nhặt đồng thời, 4 loại thưởng, giới hạn HP và nộ, vật phẩm hết hạn, đồng đội gục chỉ nhận hồi máu. Hồi sinh trả lại 1 HP. | Cần xác nhận biểu tượng bằng mắt khi chơi. |

Chạy phép thử di chuyển trong thư mục dự án bằng lệnh sau. Kết quả phụ thuộc vị trí sinh lính nên tách khỏi xUnit.

```powershell
godot --headless --fixed-fps 60 --script res://tests/godot/mobility.gd
```


## Kiểm tra bản nộp ngày 17/12/2026

Từ bản sao sạch của mã 74cfc35 đã chuẩn hóa thụt dòng, build .NET không lỗi và không cảnh báo. Godot 4.7.2 .NET kiểm tra checkpoint và đọc lại qua tiến trình riêng thành công. Kiểm tra sân báo 0 lỗi. Bài nhịp bắn ghi 24 phát, đỉnh 4, khoảng cách tối thiểu 11 tick. Bài di chuyển ghi 0 lần kẹt, chờ lâu nhất 28 tick trong một lượt. Các số liệu ngẫu nhiên có thể thay đổi.

```powershell
godot --headless res://tests/godot/checkpoint.tscn -- --write-world
godot --headless res://tests/godot/checkpoint.tscn -- --read-world
```


## Xác minh sau đợt rà soát c21a024

- Bản cũ có 78 lượt. TC79–81 bổ sung đầu vào JSON hợp lệ về cú pháp nhưng quá lớn cho float hoặc double. GameJson kiểm tra tính hữu hạn khi đọc cả cấu hình lẫn bản lưu. Khi lưu ở menu, WaveManager cũng xử lý SaveCorruptedException nếu không thể đọc bản cũ.
- Trước sửa, bài kiểm tra dồn toàn bộ địch lên sân báo thiếu một lượt sinh ở wave 8 trong một trên bốn lần chạy. Bài mặc định hiện dùng ActiveEnemyLimit của game và cho một lính thường rời sân khi chạm giới hạn. Bài thử tải riêng vẫn yêu cầu sinh cả đợt. Khi hết chỗ, hàng đợi phải giữ nguyên và việc sinh lính phải tiếp tục sau khi giải phóng chỗ.
- Cả hai bài sân đều đạt trong lần kiểm tra sau sửa. Godot ghi và đọc lại đợt 5 ở hai tiến trình thành công. Nhịp bắn đo được 23 phát, đỉnh 4, khoảng cách tối thiểu 11 tick. Kiểm tra di chuyển ghi 0 lần kẹt, chờ dài nhất 41 tick. Đây là kết quả từng lượt, vị trí sinh có ngẫu nhiên.

```powershell
godot --headless --script res://tests/godot/arenas.gd
godot --headless --script res://tests/godot/arenas.gd -- --stress
godot --audio-driver Dummy --script res://tests/godot/performance.gd
```

### Đo lại hiệu năng trên bản c21a024

Hai lượt chạy trên Windows với Intel UHD lần lượt đạt 16,9 FPS và 53,5 FPS. Thời gian khung hình p95 tương ứng 190,38 ms và 37,178 ms. Lần thứ hai chạy riêng. Sau 20 chu kỳ, cả hai lần đều còn một node. Mã thoát của bài này kiểm tra số node, không xác nhận mức FPS. Cần đo lại khi chơi thật trên máy trình diễn.
