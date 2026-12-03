# ML-Agents 학습 테스트 결과 정리 (`test_01` ~ `test_21`)

## 한눈에 보는 요약

| 테스트 | 일시 (소요시간) | 총 스텝 | 주요 설정 | 최종 보상 (`Enemy` / `Player`) | 최종 에피소드 길이 | 한 줄 요약 |
| :--- | :--- | :---: | :--- | :---: | :---: | :--- |
| **test_01** | 2026-11-07 02:53~04:15 (82.4분) | 500만 | MLP(`hidden=128`), `batch=256`, `buf=2048`, 타임스텝 `-0.0005` | `-2.449` / `-2.498` | `999.0` | 메모리 없음 + 짧은 버퍼로 대부분 타임아웃 |
| **test_02** | 2026-11-07 19:41~21:04 (83.1분) | 500만 | LSTM(`seq=64, size=128`) 추가 | `-1.407` / **`+0.849`** | `208.8` | LSTM 도입 후 플레이어 탈출 학습 성공 |
| **test_03** | 2026-11-15 19:27~20:51 (83.8분) | 500만 | 레이캐스트 수정, `hidden=256`, `mem=256`, `batch=512`, `buf=4096` | `+0.462` / `-0.557` | `128.7` | 양쪽 공방이 가장 활발했던 균형 잡힌 학습 |
| **test_04** | 2026-11-22 16:41~18:02 (81.2분) | 500만 | 회전 제거, 타임스텝 `-0.00005`, `MaxStep=10000`, 시야 보상 `+0.05` | **`+0.926`** / `-1.013` | `274.7` | 적의 체포 승률이 크게 올라 압도적 우세 |
| **test_05** | 2026-11-26 22:10 | - | 설정/로그 없음 | - | - | 미실행 또는 초반 중단된 빈 폴더 |
| **test_06** | 2026-11-27 00:27~03:05 (157.5분) | 1,000만 | `7143838` 반영(중간 보상 제거, `maxEpisodeSteps=4500`, 적 타임아웃 `0.0`), 호기심 없음 | `0.000` / `-0.500` | `899.0` | 100% 타임아웃 고정으로 학습 완전 정체 |
| **test_07** | 2026-11-27 04:20~07:07 (166.8분) | 1,000만 | `batch=1024`, `buf=20480`, `horizon=256`, `curiosity=0.02`, `maxEpisodeSteps=9000`, 적 타임아웃 `-0.5` | **`+1.000`** / `-1.000` | `86.6` | 초반 교착 돌파 후 고정 스폰 8.5초 직진 체포로 고착 |
| **test_08** | 2026-11-29 01:23~04:18 (174.8분) | 1,000만 | Prep 5초, 소리 7초, `curiosity=0.003`, `constant` lr/beta | `-0.500` / `0.000` | `1799.0` | 열쇠 100% 학습 성공, 호기심 파밍(Noisy-TV)으로 체포·탈출 포기 |
| **test_09** | 2026-11-29 (257만 중단) | 257만 / 500만 | `curiosity` 제거, 시야보상(최대 +0.2), 레이 16(`obs=264`), Prep 5초 | `-0.500` / `-0.500` | `1799.0` | 32만 스텝 이후 시야 접촉 끊기며 제자리 고착 |
| **test_10** | 2026-11-29 14:05~15:37 (92.2분) | 500만 | `batch=512`, `buf=10240`, `curiosity=0.0002`, 시야보상(+0.2/+0.2), 레이 16 | `-0.311` / `-0.353` | `1799.0` | 제자리 고착 돌파·호기심 안정, 단 상호 까꿍 균형(`-0.30`)에 안착 |
| **test_11** | 2026-11-29 15:48~16:50 (61.5분) | 500만 | `--no-graphics` 4병렬, 적 접근(+0.2), 플레이어 노출(-0.2), `curiosity=0.0006` | **`+1.197`** / `-1.100` | `146.9` | 적 85만 돌파·421~463만 첫 공방(88초 생존), 플레이어 열쇠 0회 |
| **test_12** | 2026-11-29 17:12~18:26 (74.2분) | 459만 / 500만 | `--no-graphics`, 대칭 스폰 반전, 매 스텝 `-0.0001`, 타임아웃 `0.0`, `curiosity=0.0006` | `-0.875` / `-0.900` | `1799.0` | 스폰 반전 후 중간 길잡이 없이 탐색 약해 타임아웃 고착 |
| **test_13** | 2026-11-29 18:36~19:39 (62.4분) | 500만 | `--no-graphics` 4병렬, 대칭 스폰, 타임아웃 `-0.5`, `curiosity=0.0015`, `beta=0.002` | `-1.000` / **`+1.000`** | `203.5` | 중반 체포·탈출 1:1 공방 후 플레이어 20초 탈출 100% 완성 |
| **test_14** | 2026-11-29 19:50~20:59 (69.5분) | 500만 (이어서) | `--initialize-from=test_13`, 동일 설정·4병렬 | `-0.818` / **`+0.864`** | `274.8` | 4차례 역전 공방 전개(70~137초 장기전), 적 Entropy 2.64 과다 |
| **test_15** | 2026-11-30 01:15~03:28 (132.5분) | 1,000만 | 백지 10M, 대칭 스폰, Prep 5초, `curiosity=0.0012`, `beta=0.002(linear)` | `-0.707` / **`+0.780`** | `216.1` | 450~600만 50:50 격전·98초 장기전, 후반 `Entropy 1.92/1.25` 대폭 안정 |
| **test_16** | 2026-12-01 19:57~21:57 (120.5분) | 1,000만 | 랜덤 벽(7)·상자(4, 대칭 해제), 고정 스폰, `SphereCast=0.4`, 4병렬 | **`-0.077`** / **`+0.244`** | `354.7` (후반 평균 `281.4`) | 650~1,000만 350만 스텝 연속 49:51 초박빙 격전(역대 최고 균형) |
| **test_17** | 2026-12-01 23:13~01:15 (121.5분) | 1,000만 | 좌우대칭 새 맵(랜덤 벽12·상자4), 상자 잠금 시작, 적 속도 `6.5` | `-0.843` / **`+0.882`** | `185.1` (후반 평균 `197.6`) | 초반 550만 잠긴 상자 정체 후 플레이어 해제·탈출 99% 완성, 990만 적 첫 반격 |
| **test_18** | 2026-12-02 01:25~03:30 (125.7분) | 1,000만 (이어서) | `--initialize-from=test_17`, 동일 설정·4병렬 | **`+0.125`** / **`-0.062`** (후반 200만 `+0.072`/`+0.052`) | `679.6` (후반 200만 `727.4`) | 적 대역전(`Entropy 1.13` 역대 최저), 후반 50:50이나 왼쪽 통로·상자 줄다리기 고착 |
| **test_19** | 2026-12-02 18:31~20:32 (121.0분) | 1,000만 | 상자 벽 뚫기 방지(`preventObstacleClipping=true`), 백지 10M, 4병렬 | `-0.500` / `0.000` (후반 100만 `-0.463`/`+0.016`) | `1799.0` (후반 100만 `1737.1`) | 83.4% 열린 우회로 부재로 타임아웃 고착·호기심 파밍(`Cur 0.60/0.38`, 탈출 356회) |
| **test_20** | 2026-12-03 00:32~02:13 (101.4분) | 1,000만 | ICM 제거+`5×5m` 구역방문(`+0.005`/상한`+0.12`), 미니맵(12/11), 50% 랜덤맵, 좌우스폰`±8m`, 120초 | `-0.434` / `-0.446` (후반 100만 `-0.433`/`-0.447`) | `1199.0` | 스폰 복도(`11~13칸`) 왕복 국소 최적점 고착 (열쇠·체포·탈출 0회) |
| **test_21** | 2026-12-03 09:53~12:16 (142.3분) | 1,000만 | 구역방문 제거 + ICM(`0.0012`) 복구, 미니맵(12/11), 50% 랜덤맵, 좌우스폰`±8m`, 앞쪽 즉시 배치 | `-0.958` / **`+0.917`** (후반 50만 `-0.923`/`+0.910`) | `312.1` (후반 50만 `248.9`) | `111만` 역대 최단 돌파·탈출 `18,088회`(Noisy-TV 0%), 적 2회 반격 후 플레이어 95% 우세 |

---

## 테스트별 상세 기록

### 1. `test_01` (2026-11-07)
- **설정**: `max_steps=5,000,000`, `batch_size=256`, `buffer_size=2048`, `time_horizon=128`, `hidden_units=128`, **LSTM(`memory`) 없음**, `curiosity` 없음, `MaxStep=5000`(결정 999), `DefaultTimeStepPenalty=-0.0005`
- **결과**:
  - `Enemy`: `-2.500 -> -2.449` (`min=-2.500`, `max=-1.137`)
  - `Player`: `-2.500 -> -2.498` (`min=-2.588`, `max=-2.183`)
  - `Episode Length`: `999.0 -> 999.0` (`min=751.833`)
- **분석**: 메모리(LSTM)가 없어 미로 내 이전 탐색/소리 맥락을 유지하지 못했고, 대부분 999스텝 타임아웃으로 종료됨.

### 2. `test_02` (2026-11-07)
- **변경점**: 네트워크에 **LSTM 메모리(`sequence_length=64`, `memory_size=128`)** 추가 (`batch=256`, `buf=2048`, `hidden=128`)
- **결과**:
  - `Enemy`: `-2.500 -> -1.407` (`max=+0.332`)
  - `Player`: `-2.500 -> +0.849` (`max=+1.021`)
  - `Episode Length`: `999.0 -> 208.809` (`min=180.604`)
- **분석**: LSTM 도입으로 플레이어가 미로와 열쇠/탈출문 경로를 기억해 안정적인 탈출 학습에 성공. 적은 추격 학습이 덜 따라와 플레이어 우세로 마무리.

### 3. `test_03` (2026-11-15)
- **변경점**: 레이캐스트 센서 수정 및 네트워크·배치 확장 (`batch_size=512`, `buffer_size=4096`, `hidden_units=256`, `memory_size=256`)
- **결과**:
  - `Enemy`: `-2.497 -> +0.462` (`max=+0.649`)
  - `Player`: `-2.500 -> -0.557` (`max=+1.221`)
  - `Episode Length`: `999.0 -> 128.684` (`min=97.723`)
- **분석**: 적도 추격·체포를 학습하기 시작하면서 양쪽 모두 승패를 주고받는 가장 역동적인 결과를 보임.

### 4. `test_04` (2026-11-22)
- **변경점**: 리팩토링 및 이동 시 회전 제거, `DefaultTimeStepPenalty` 완화(`-0.0005 -> -0.00005`), 에피소드 길이 2배 확대(`MaxStep=10000`, 결정 1999), 적 시야 포착 1회 보상(`playerInSightReward=0.05`)
- **결과**:
  - `Enemy`: `-0.484 -> +0.926` (`max=+1.012`)
  - `Player`: `-0.437 -> -1.013` (`max=-0.375`)
  - `Episode Length`: `1999.0 -> 274.667` (`min=153.857`)
- **분석**: 시야 보상과 줄어든 타임스텝 페널티 덕분에 적이 매우 빠르게 플레이어를 포착·체포하는 방향으로 수렴(체포 승률 압도적).

### 5. `test_05` (2026-11-26)
- **상태**: `configuration.yaml` 및 `.tfevents` 로그가 없는 빈 실행 폴더. 실제 학습이 진행되지 않았거나 즉시 중단됨.

### 6. `test_06` (2026-11-27 00:27 ~ 03:05)
- **변경점**: 커밋 `7143838`(`보상함수 규칙 수정`) 및 레벨 소폭 수정 반영
  - 중간 보상(`DefaultTimeStepPenalty`, `playerInSightReward`) 전면 제거
  - `MaxStep=0` + `MazeArea.maxEpisodeSteps=4500`(결정 899)
  - `PlayerEscapeReward=0.5`, `PlayerTimeoutPenalty=-0.5`, **`EnemyTimeoutReward=0.0`**
  - `curiosity` 없음, `max_steps=10,000,000`, `batch=512`, `buf=4096`
- **결과**:
  - `Enemy`: `0.000 -> 0.000` (721개 로그 전부 `0.000`, `ValueLoss=3.17e-8`)
  - `Player`: `-0.500 -> -0.500` (초반 58만 스텝 이후 전부 `-0.500`)
  - `Episode Length`: `899.0` 고정
- **분석**: 중간 보상과 호기심 보상이 모두 없는 상태에서 제한 시간(`4500`스텝)까지 짧아져, 랜덤 탐색으로 체포·탈출을 단 한 번도 경험하지 못한 채 1,000만 스텝이 종료됨.

### 7. `test_07` (2026-11-27 04:20 ~ 07:07)
- **변경점**: `test_06`의 교착을 깨기 위해 아래 항목 수정
  - `batch_size=1024`, `buffer_size=20480`, `time_horizon=256`
  - `curiosity` 추가 (`strength=0.02`, `gamma=0.99`, `hidden=128`)
  - `maxEpisodeSteps=9000`(결정 1799), `EnemyTimeoutReward=-0.5`
- **결과**:
  - `Enemy`: `-0.500 -> +1.000` (423만 스텝 이후 `+1.000` 고정 / `Curiosity`: `0.785 -> 0.312`, 최대 `30.092`)
  - `Player`: `-0.500 -> -1.000` (평균 외재 보상 `-0.5` 초과 기록 0회 / `Curiosity`: `0.428 -> 0.812`, 최대 `25.488`)
  - `Episode Length`: `1799.0 -> 86.611` (`min=75.534`, 423만 스텝 이후 `80~89` 고정)
- **분석**: 호기심 보상 덕분에 `test_06`의 무학습 교착은 돌파했으나, 스폰 위치가 고정되어 있어 적이 약 8.5초 직진 체포 루트를 외운 뒤로는 600만 스텝 가까이 동일 패턴으로 고착됨. 또한 `curiosity.strength=0.02`가 외재 보상 대비 커서 플레이어가 탈출 대신 호기심 점수 쪽에 머무르는 경향 확인.

### 8. `test_08` (2026-11-29 01:23 ~ 04:18, 174.8분)
- **변경점**: 고정 스폰 암기 차단 및 소리 활용 유도를 위해 아래 항목 수정
  - `enemyPrepDuration=5.0f` (초반 술래 5초 대기), `soundDuration=7.0f` (상자·열쇠 소리 유지 시간 연장)
  - `curiosity.strength=0.003` (하향)
  - 스케줄러 변경: `learning_rate_schedule=constant` (`3.0e-4`), `beta_schedule=constant` (`3.0e-3`), `epsilon_schedule=linear`
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -0.500` (`min=-0.500`, `max=+1.000`) / `Curiosity 0.101 -> 3.161` (`max=3.689`) / `Entropy 2.112 -> 2.571`
  - `Player`: `Extrinsic -0.500 -> 0.000` (200만 스텝부터 열쇠 100% 획득, `674/701` 로그, 탈출 `0/701`) / `Curiosity 0.094 -> 2.553` (`max=5.156`) / `Entropy 2.112 -> 1.785 -> 2.562`
  - `Episode Length`: `1799.0` (`min=533.0`, 466만·471만 스텝에서 일시 체포 성공)
- **분석**:
  - 5초 대기 덕분에 플레이어가 열쇠 획득(`+0.5`)을 100% 학습하고 매 판 7초 열쇠 소리를 발생시키는 데 성공함.
  - 그러나 1,799스텝 끝까지 버티면 누적 호기심 보상(`+2.55 ~ +3.16`)이 실제 승리 보상(`+1.0`)보다 커지는 **Noisy-TV 해킹**이 발생해, 적(471만 스텝 체포 총 `+1.423` vs 타임아웃 총 `+2.661`)과 플레이어 모두 에피소드를 끝내지 않고 무작위 움직임으로 호기심 점수만 파밍함.

### 9. `test_09` (2026-11-29, 257만 스텝 중단)
- **변경점**:
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): `curiosity` 제거 (`extrinsic` 전용), `max_steps=5,000,000`
  - [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs): 상한 있는 시야 보상 `UpdateSightRewards()` 추가 (적 시야 유지 `+0.0005f/tick` 최대 `+0.2f`, 플레이어 2초 이탈 `+0.05f` 쿨타임 5초 최대 `+0.2f`)
  - [unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity): `m_RaysPerDirection` `8 -> 16` (`obs_0 = 264`)
- **결과**:
  - `Enemy`: `-0.479 -> -0.500` (`30k~320k` 구간 8개 로그에서 시야 보상 발생 `max=-0.4125`, `440k~2570k` 전부 `-0.5000`, `ValueLoss=0.0001`, `Entropy=2.127`)
  - `Player`: `-0.478 -> -0.500` (`30k~320k` 구간 8개 로그에서 시야 이탈 보상 발생 `max=-0.3875`, `440k~2570k` 전부 `-0.5000`, `ValueLoss=0.0001`, `Entropy=2.064`)
  - `Episode Length`: `1799.0` 고정
- **분석**:
  - 초반 32만 스텝까지는 시야 보상·이탈 보상이 정상 동작했으나, `curiosity`가 완전히 꺼져 있어 이후 에이전트들이 시야 밖 구석으로 치우치자 보상 분산이 0(`-0.5000` 상수)이 되며 제자리 떨림으로 고착됨.
  - `buffer_size=20480`으로 인해 257만 스텝 동안 업데이트 횟수(118회)가 적었던 점도 초반 탐색 유지에 불리하게 작용함.

### 10. `test_10` (2026-11-29 14:05 ~ 15:37, 92.2분)
- **변경점**:
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): `batch_size` `1024 -> 512`, `buffer_size` `20480 -> 10240`, `curiosity.strength=0.0002` 재도입
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -0.311` (`min=-0.500`, `max=-0.300`) / `Curiosity 0.026 -> 0.025` / `Entropy 2.112 -> 1.920` (`min=1.769`)
  - `Player`: `Extrinsic -0.500 -> -0.353` (`min=-0.500`, `max=-0.288`) / `Curiosity 0.021 -> 0.012` / `Entropy 2.112 -> 1.854` (`min=1.733`)
  - `Episode Length`: `1799.0` 고정 (체포·탈출 0회)
- **분석**:
  - 호기심 파밍은 완전히 차단되고 엔트로피도 정상 하향 수렴했으나, **248만 스텝부터 양쪽이 정확히 `-0.300`에 동시 안착**함.
  - 적은 멀리서 시야 8초만 유지하면 상한 `+0.20`을 얻고, 플레이어도 적 근처에서 보였다 숨기를 4번 반복하면 상한 `+0.20`을 얻어 **체포·열쇠·탈출 없이 서로 `+0.20`만 챙기는 '상호 까꿍 균형'**에 머무름.
  - 또한 `curiosity=0.0002`는 정상 엔트로피(`1.8`)에서 `0.002~0.012`로 너무 약해 미로 깊숙한 열쇠 탐색을 충분히 밀어주지 못함.

### 11. `test_11` (2026-11-29 15:48 ~ 16:50, 61.5분)
- **변경점**:
  - [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs): 적 최단 거리 접근 보상(`+0.2` 상한) + 플레이어 시야 노출 페널티(`-0.2` 상한)
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): `curiosity.strength=0.0006`
  - 실행 방식: Windows 빌드(`build/My project (1).exe`) + `--num-envs=4 --no-graphics` (64환경 병렬, 시간 33% 단축)
- **결과**:
  - `Enemy`: `Extrinsic -0.463 -> +1.197` (`max=+1.200`, `408/437` 로그 체포 성공) / `Curiosity 0.109 -> 0.002` / `Entropy 2.112 -> 1.466`
  - `Player`: `Extrinsic -0.519 -> -1.100` (열쇠·탈출 0회, `410/437` 피체포) / `Curiosity 0.095 -> 0.002` / `Entropy 2.112 -> 1.846`
  - `Episode Length`: `1799.0 -> 146.9` (`min=139.8`)
- **분석**:
  - 적이 85만 스텝 만에 체포를 돌파했고, **421만~463만 스텝 구간에서 플레이어가 회피 경로를 찾아 에피소드 길이가 `786~888`스텝(약 88초)까지 늘어나는 첫 공방**이 나타남.
  - 다만 고정 스폰과 비대칭 접근 보상 영향으로 적이 스폰 경로를 먼저 학습했고, 플레이어는 초반에 가만히 있다가 적 레이캐스트에 반응해 도망치기만 할 뿐 열쇠·탈출을 한 번도 경험하지 못함.

### 12. `test_12` (2026-11-29 17:12 ~ 18:26, 74.2분, 459만 스텝 중단)
- **변경점**:
  - [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs), [MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs): 대칭 스폰 반전(`randomizeSymmetricSpawn = true`) 추가, 접근/시야 보상 제거, 매 스텝 `-0.0001f` 감점 + 타임아웃 추가 보상 `0.0f`
  - 실행 방식: `build/My project (1).exe --no-graphics` (1프로세스 16환경)
- **결과**:
  - `Enemy`: `Extrinsic -0.875 -> -0.875` (`max=+0.717`, 79만·83만 스텝 체포 2회) / `Curiosity 0.100 -> 0.050` (`max=0.220`) / `Entropy 2.112 -> 1.685`
  - `Player`: `Extrinsic -0.900 -> -0.900` (`min=-1.618`, `max=-0.400`, 열쇠 극소수·탈출 0회) / `Curiosity 0.075 -> 0.080` (`max=0.301`) / `Entropy 2.111 -> 1.926`
  - `Episode Length`: `1799.0` (`min=616.0`)
- **분석**:
  - 스폰 반전으로 고정 루트 암기가 차단된 상태에서 중간 접근 보상까지 빠지자, `curiosity=0.0006`만으로는 미로 탐색 강도가 부족해 초반 2회 체포 이후 거의 전 판 타임아웃으로 종료됨.

### 13. `test_13` (2026-11-29 18:36 ~ 19:39, 62.4분)
- **변경점**:
  - [MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs): `DefaultTimeStepPenalty` 제거 (매 스텝 감점 0)
  - [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs): 타임아웃 페널티 `Player -0.5f / Enemy -0.5f` 복구
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): `curiosity.strength=0.0015`, `beta=0.002`
  - 실행 방식: `build/My project (1).exe --num-envs=4 --no-graphics` (64환경 병렬)
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -1.000` (`min=-1.000`, `max=+1.000`, 체포 `94/355` 로그, 탈출 허용 `97/355` 로그) / `Curiosity 0.204 -> 0.043` (`max=1.020`) / `Entropy 2.112 -> 2.449`
  - `Player`: `Extrinsic -0.500 -> +1.000` (`339/355` 열쇠·탈출, `114/355` 탈출 성공) / `Curiosity 0.238 -> 0.045` (`max=0.734`) / `Entropy 2.112 -> 2.023`
  - `Episode Length`: `1799.0 -> 203.5` (약 20.3초)
- **분석**:
  - **11만~225만**: 호기심 탐색(Noisy-TV 없음)으로 양쪽 대칭 스폰에서 플레이어가 열쇠 획득을 학습함.
  - **233만~384만**: 체포와 탈출이 거의 1:1로 맞붙는 본격적인 공방 전개.
  - **401만~500만**: 플레이어가 약 20.3초 만에 양쪽 스폰에서 열쇠→탈출을 100% 완성. 적이 20초 고속 탈출(매 판 열쇠 소리 100% 발생)에 본격 대응하기 직전에 500만 스텝이 종료됨.

### 14. `test_14` (2026-11-29 19:50 ~ 20:59, 69.5분)
- **변경점**: 코드·빌드·설정 변경 없이 `--initialize-from=test_13`으로 500만 스텝 추가 학습 (`build/My project (1).exe --num-envs=4 --no-graphics`)
- **결과**:
  - `Enemy`: `Extrinsic -1.000 -> -0.818` (`max=+0.294` @483만, `ext > 0` 순승리 8구간 / `ext > -0.5` `107/499`) / `Curiosity 0.004 -> 0.070` (`max=0.689`) / **`Entropy 2.503 -> 2.642`** (`max=2.723`)
  - `Player`: `Extrinsic +1.000 -> +0.864` (`ext > 0.5` `310/499`, `ext < 0` `0/499`) / `Curiosity 0.004 -> 0.041` (`max=0.274`) / `Entropy 1.997 -> 2.132`
  - `Episode Length`: `166.8 -> 274.8` (중반 242만~386만 구간 `678~1376` 장기 공방전 전개)
- **분석**:
  - 94~121만(1차 반격), 169~208만(2차), 242~398만(3차 70~137초 장기전), 458~500만(4차, 적 `+0.294` 최고점)까지 **4차례 역전 공방**이 이어지며 지금까지 중 가장 역동적인 결과를 보임.
  - 다만 플레이어 우세(약 7:3~8:2)가 유지되었고, 패배 구간에서 `Enemy`의 `Entropy`가 `2.64~2.72`까지 치솟아 추격 정밀도가 떨어지는 점이 과제로 남음.

### 15. `test_15` (2026-11-30 01:15 ~ 03:28, 132.5분)
- **변경점**: 백지 1,000만 스텝 단일 실행 (`build/My project (1).exe --num-envs=4 --no-graphics`), `enemyPrepDuration=5.0`, `curiosity.strength=0.0012` (Enemy/Player 동일), `beta=2.0e-3 (linear)`, `lr=3.0e-4 (constant)`, `epsilon=0.2 (linear)`
  - (참고: 앞선 1차 `~476만` Noisy-TV 및 2차 `~247만` `-0.5` 교착 시도는 폐기 후 `--force` 재실행)
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -0.707` (`min=-1.000`, `max=+1.000`, `mean=-0.584`, `ext > 0` 76/751, 체포 구간 `185/751`) / `Curiosity 0.214 -> 0.012` (`max=0.445`) / **`Entropy 2.112 -> 1.922`** (`max=2.389`)
  - `Player`: `Extrinsic -0.500 -> +0.780` (`min=-1.000`, `max=+1.000`, `mean=+0.442`, `ext > 0.5` 326/751, 열쇠·탈출 `726/751`) / `Curiosity 0.170 -> 0.014` (`max=0.357`) / **`Entropy 2.112 -> 1.250`** (`min=1.249`)
  - `Episode Length`: `1799.0 -> 216.1` (`min=153.3` @507만, `mean=729.2`)
- **분석**:
  - **0~350만**: 플레이어 열쇠 획득·소리 기반 안정화 (Noisy-TV 없음).
  - **350만~450만**: 376만 첫 탈출(`+1.0`) 후 교전 개시.
  - **450만~600만**: **150만 스텝 연속 50:50 격전** (`Len 193~218`, `E -0.05~+0.01`, `P +0.24~+0.27`, 490만 58.1% / 580만 58.8% 체포 — 열쇠 획득 후 체포와 탈출이 반반으로 맞붙음).
  - **600만~750만**: `Len 925~980` (68~98초) 장기 회피전 후 플레이어 돌파.
  - **750만~1000만**: 플레이어 20~23초 고속 탈출 숙달, 적은 822~861만 1차 반격 및 982~1000만 막판 반격(`991만 -0.641`, 최종 `-0.707`, 체포율 약 15%). `beta_schedule: linear` 덕분에 `test_14`의 후반 엔트로피 폭주(`2.64/2.13`)를 `1.92/1.25`로 대폭 개선.

### 16. `test_16` (2026-12-01 19:57 ~ 21:57, 120.5분)
- **변경점**:
  - [MazeLayoutRandomizer.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeLayoutRandomizer.cs) 도입: 매 에피소드 `RandomWalls` 7개(활성 비율 30~70%)·`RandomBoxes` 4개(활성 비율 30~70%) 개별 무작위 토글(`enforceWallSymmetry=false`, `enforceBoxSymmetry=false`), 2D 격자 BFS 연결성 검증(128/128 조합 통과)
  - [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs): `randomizeSymmetricSpawn = false` (고정 스폰 복구), `enemyPrepDuration = 5.0초`, `soundDuration = 7.0초` 유지
  - [unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity): `m_SphereCastRadius` `0.25 -> 0.4`, 16개 `MazeArea` 복제 + `build/My project (1).exe --num-envs=4 --no-graphics` (64환경 병렬)
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): `Enemy`/`Player` 모두 `max_steps = 10,000,000` 통일, `curiosity.strength = 0.0012`, `beta = 2.0e-3 (linear)`, `lr = 3.0e-4 (constant)`, `epsilon = 0.2 (linear)`
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -0.077` (`min=-0.520` @723만, `max=+1.000` @124만, `mean=+0.070`, `ext > 0` `369/791`, 최종 100만 평균 `-0.025`) / `Curiosity 0.168 -> 0.062` (`max=1.051` @272만) / **`Entropy 2.112 -> 1.496`** (`min=1.481` @994만)
  - `Player`: `Extrinsic -0.500 -> +0.244` (`min=-1.000` @124만, `max=+0.640` @723만, `mean=-0.210`, `ext > 0` `362/791`, 최종 100만 평균 `+0.236`) / `Curiosity 0.139 -> 0.021` (`max=0.687` @92만) / **`Entropy 2.112 -> 2.005`** (`max=2.503` @431만)
  - `Episode Length`: `1799.0 -> 354.7` (`min=170.4` @942만, `mean=783.2`, 최종 100만 평균 `281.4`, 최종 50만 평균 `255.2`)
  - **런타임 안정성**: 4개 워커 로그 합계 탈출 성공 `5,482회`, `MazeLayoutRandomizer` 폴백 경고 `0회`, 예외/에러 `0회`
- **분석**:
  - **0~300만**: 랜덤 벽/상자 환경 적응 및 탐색 진행 (`124만` 첫 체포, `137만` 첫 열쇠 신호, Noisy-TV 없음).
  - **300만~550만**: 적 선공 돌파. `500~560만` 구간 `Enemy +0.91 ~ +0.975`, `Len ~300`으로 적이 약 95% 체포 우세를 점함.
  - **550만~650만**: 플레이어 반격 시작. `550~580만` 구간에서 열쇠 선획득(`E+P` `+0.08 -> +0.42`)을 익힌 뒤, `580~620만` 장기 회피전(`Len 894~1357`)을 거쳐 `608만` 첫 `P > 0`, `640만` 안정적 탈출 루트 완성.
  - **650만~1,000만 (350만 스텝 연속 초박빙 균형)**: 해당 350만 스텝 평균 `E -0.076 / P +0.264 / Len 334.9`(추산 체포 46.2% vs 탈출 53.8%), 특히 **최종 100만 스텝(900만~1,000만) 평균 `E -0.025 / P +0.236 / Len 281.4`**로 **체포 약 48.7% vs 탈출 약 51.3%**의 완벽한 50:50 격전을 유지함. `E+P ≈ +0.211`에서 열쇠 획득 후 체포 비중이 약 42.2%로 추산되어 전체 에피소드의 **93% 이상에서 열쇠 획득 후 탈출·추격 승부**가 벌어짐.
  - **핵심 요인**: 랜덤 벽/상자가 플레이어의 20초 고정 루트 암기를 차단한 반면, 고정 스폰 + `SphereCastRadius=0.4` + `beta linear` 조합으로 적의 추격 정밀도(`Entropy 1.496`)가 크게 상승해 `test_15`의 일방적 플레이어 우세(85:15)를 완전 균형(49:51)으로 해소함.

### 17. `test_17` (2026-12-01 23:13 ~ 01:15, 121.5분)
- **변경점**:
  - [unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity): 좌우대칭 루프형 새 맵 적용(`RandomWalls` 12개, `RandomBoxes` 4개, `Keys` 좌/우 중앙 등거리 `5.0초/4.9초`, `Doors` 좌상/우상단 대칭), 16개 `MazeArea` 복제 + `build/My project (1).exe --num-envs=4 --no-graphics` (64환경 병렬)
  - [MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs): `startLocked = true` (8개 상자 전체 잠금 시작, 고정 상자 4개가 좌/우 외곽 통로 차단), 랜덤 벽([RandomWall_Material.mat](file:///c:/Users/qwer/Documents/unity/Assets/RandomWall_Material.mat) 주황)·랜덤 상자(보라/청록) 시각 구분
  - [EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs): `Enemy` 이동 속도 `6.0 -> 6.5` (`Player` `6.0` 유지)
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): `test_16`과 동일 (`max_steps = 10,000,000`, `curiosity = 0.0012`, `beta = 2.0e-3 linear`, `lr = 3.0e-4 constant`, `epsilon = 0.2 linear`)
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -0.843` (`min=-1.000` @344만, `max=+1.000` @225만, `mean=-0.649`, 최종 100만 평균 `-0.986`, 997만 `-0.720` 반격) / `Curiosity 0.127 -> 0.027` (`max=0.901` @351만) / **`Entropy 2.112 -> 2.387`** (`max=2.533` @812만)
  - `Player`: `Extrinsic -0.500 -> +0.882` (`min=-1.000` @225만, `max=+1.000` @344만, `mean=+0.080`, 최종 100만 평균 `+0.985`, 850~950만 `+0.985~+0.991`) / `Curiosity 0.121 -> 0.021` (`max=2.676` @225만) / **`Entropy 2.112 -> 2.102`** (`max=2.886` @709만)
  - `Episode Length`: `1799.0 -> 185.1` (`min=184.9` @983만, `mean=1240.4`, 최종 100만 평균 `197.6`)
  - **런타임 안정성**: 4개 워커 로그 합계 탈출 성공 `9,533회`, `MazeLayoutRandomizer` 폴백 경고 `0회`, 예외/에러 `0회`
- **분석**:
  - **0~550만**: 잠긴 상자 4개 + 중앙 랜덤 벽 조합(51.5% 봉쇄 구조) 돌파 전까지 `Len 1715~1799` 타임아웃 장기 정체 (`225만` 첫 체포, `296만` 첫 열쇠 신호).
  - **600~850만**: 열쇠(`+0.5`) 보상이 있는 플레이어가 먼저 돌파해 **잠긴 상자 3초 해제 → 치우기 → 열쇠 → 탈출**을 완성(`850~950만` 탈출률 `~99%`, `Len 185~203`).
  - **950~1,000만**: 패배 구간에서 적 `Entropy`가 `2.51`까지 퍼졌으나, 종료 직전 `990~1,000만`에서 `-1.000 -> -0.720 -> -0.843`(`E+P = +0.039`, `Entropy 2.387`)로 첫 반격이 시작됨.

### 18. `test_18` (2026-12-02 01:25 ~ 03:30, 125.7분)
- **변경점**:
  - 코드·씬·빌드·[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml) 변경 없이 `--initialize-from=test_17`으로 `1,000만` 스텝 추가 학습 (`build/My project (1).exe --num-envs=4 --no-graphics`, 64환경 병렬, `beta`/`epsilon` linear 스케줄 초기화)
- **결과**:
  - `Enemy`: `Extrinsic -0.963 -> +0.125` (`min=-1.000` @6만, `max=+0.700` @971만, `mean=-0.488`, `ext > 0` `158/1000`, 후반 200만 평균 `+0.072`, 최종 100만 평균 `+0.082`) / `Curiosity 0.0004 -> 0.019` (`max=0.061` @591만) / **`Entropy 2.394 -> 1.125`** (`min=1.028` @861만, 역대 최저 수렴)
  - `Player`: `Extrinsic +0.972 -> -0.062` (`min=-0.400` @971만, `max=+1.000` @6만, `mean=+0.570`, `ext > 0` `903/1000`, 후반 200만 평균 `+0.052`, 최종 100만 평균 `+0.023`) / `Curiosity 0.0005 -> 0.061` (`max=0.098` @988만) / **`Entropy 2.092 -> 1.788`** (`min=1.728` @980만)
  - `Episode Length`: `182.4 -> 679.6` (`min=182.4` @1만, `max=1412.6` @989만, `mean=383.5`, 후반 200만 평균 `727.4`, 최종 100만 평균 `786.1`, 최종 50만 평균 `858.0`)
  - **런타임 안정성**: 4개 워커 로그 합계 탈출 성공 `25,952회`, `MazeLayoutRandomizer` 폴백 경고 `0회`, 예외/에러 `0회`
- **분석**:
  - **0~200만**: 적의 1차 반격 (`E -0.963 -> -0.452`, `Len 182 -> 276`).
  - **200~550만**: 플레이어가 1차 반격을 뚫고 22초 고속 탈출을 재확립했으나(`P +0.86~+0.90`, `E -0.87`), 같은 기간 `Enemy Entropy`가 `2.025 -> 1.465`로 꾸준히 내려가며 추격 정밀도를 축적함.
  - **550~800만**: **적의 본격적인 대역전**. `Enemy`가 `-0.819 -> -0.533 -> -0.228 -> -0.123`으로 급반등했고, 플레이어도 단순 직선 탈출이 막히며 `Len 225 -> 415 -> 656`스텝(약 65초)의 장기 회피·우회전으로 진화함.
  - **800~1,000만 (후반 200만 스텝 50:50 장기 공방)**: `800만` 스텝에 적이 평균 플러스(`+0.086`)로 전환한 뒤, 후반 200만 스텝 평균 **`E +0.072 / P +0.052`**(최종 100만 **`+0.082 / +0.023`**), 평균 에피소드 길이 **`727.4~858.0`스텝(73~86초)**에 안착함.
  - **실제 육안 검증 문제 (왼쪽 통로 편중 + 상자 밀고 당기기 고착)**:
    - 고정 스폰에서 `test_17`이 왼쪽 루트만 학습해 둔 상태로 이어받다 보니, **적과 플레이어 모두 왼쪽 통로로만 몰리는 단일 루트 편향**이 고착됨.
    - 상자 해제는 3초인 반면 잡았다 놓으면 0초 만에 즉시 재잠금(`autoLock`)되고 쿨타임도 1초뿐인 점, 그리고 열쇠(`+0.5`) 획득 후 타임아웃(`-0.5`, 합계 `0.0`) + 상자 조작 호기심(`Player Curiosity 0.02 -> 0.061`)이 겹쳐 **무한 상자 밀고 당기기로 시간을 끄는 현상**이 확인됨.

### 19. `test_19` (2026-12-02 18:31 ~ 20:32, 121.0분)
- **변경점**:
  - [MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs): 상자 운반 중 장애물(벽·다른 상자) 관통 방지(`preventObstacleClipping = true`, X/Z축 분리 슬라이딩 `BoxCastNonAlloc`/`OverlapBoxNonAlloc`) 추가 및 [unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity) 128개 상자 전체 반영
  - 백지 1,000만 스텝 단일 실행 (`build/My project (1).exe --num-envs=4 --no-graphics`, 64환경 병렬), [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)·보상 규칙은 `test_17`/`test_18`과 동일
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -0.500` (`min=-0.800` @728만, `max=+1.000` @115만, `mean=-0.332`, 최종 100만 평균 `-0.463`) / **`Curiosity 0.117 -> 0.596`** (`max=1.076` @221만, 최종 100만 평균 `0.442`) / **`Entropy 2.112 -> 2.581`** (`max=2.658` @953만)
  - `Player`: `Extrinsic -0.500 -> 0.000` (`min=-1.000` @115만, `max=+0.600` @728만, `mean=-0.173`, 최종 100만 평균 `+0.016`) / **`Curiosity 0.113 -> 0.380`** (`max=1.223` @355만, 최종 100만 평균 `0.396`) / **`Entropy 2.112 -> 2.415`** (`max=2.536` @825만)
  - `Episode Length`: `1799.0 -> 1799.0` (`min=345.0` @252만, `mean=1644.3`, 최종 100만 평균 `1737.1`)
  - **런타임 안정성**: 4개 워커 로그 합계 탈출 성공 **`356회`** (`test_17` `9,533회`, `test_18` `25,952회` 대비 급감), `MazeLayoutRandomizer` 폴백 경고 `0회`, 예외/에러 `0회`
- **분석**:
  - `preventObstacleClipping = true`로 `6m` 잠긴 상자가 `6.65m` 외곽 통로 벽을 뚫고 밀리지 않게 되자, 기존 BFS가 상자를 장애물로 보지 않아 전체 랜덤 배치의 **83.4%에서 상자 해제 없이 통과 가능한 우회 경로가 아예 막히는 구조**가 됨.
  - 그 결과 양쪽 모두 초반 돌파에 실패해 180초(`1799`스텝) 타임아웃에 머물렀고, 긴 에피소드 동안 호기심 보상(`E_Cur 0.596`, `P_Cur 0.380`)과 엔트로피(`2.58 / 2.42`)가 다시 부풀며 Noisy-TV 정체로 붕괴함.

### 20. `test_20` (2026-12-03 00:32 ~ 02:13, 101.4분)
- **변경점**:
  - [MazeLayoutRandomizer.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeLayoutRandomizer.cs): BFS·대칭·시드 풀 제거, `RandomWalls` 12개 중 6개·`RandomBoxes` 4개 중 2개 단순 50% 활성화(`activeRatio = 0.5`)
  - [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs): `maxEpisodeSteps = 6000`(120초), 좌우 스폰 미세 분산(`spawnHorizontalJitter = 8.0m`), `5×5m` 구역 방문 탐색 보상(`+0.005`/칸, 상한 `+0.12`, 시작 칸·적 Prep 5초 제외) 추가
  - [MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs), [MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs): `LastMoveDirection` 기반 상자 앞쪽 즉시 배치(`carryClearance = 0.8m`, 운반 중 벽 충돌 제거), 미니맵 관측(`Enemy 11 / Player 12`차원) 추가
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): ICM `curiosity` 제거 (`extrinsic` 전용, `max_steps = 10,000,000`)
- **결과**:
  - `Enemy`: `Extrinsic -0.473 -> -0.434` (`min=-0.490` @54만, `max=-0.425` @908만, `mean=-0.452`, 최종 100만 평균 `-0.433`) / `Entropy 2.112 -> 1.901` (`min=1.828` @403만)
  - `Player`: `Extrinsic -0.473 -> -0.446` (`min=-0.485` @182만, `max=-0.428` @32만, `mean=-0.456`, 최종 100만 평균 `-0.447`) / `Entropy 2.112 -> 1.996` (`min=1.659` @436만)
  - `Episode Length`: `1199.0` 완전 고정 (`min=1199.0`, 100% 타임아웃)
  - **런타임 안정성**: 4개 워커 로그 합계 탈출 성공 **`0회`**, 체포 **`0회`**, 열쇠 **`0회`**, 예외/에러 `0회`
- **분석**:
  - `Player`가 얻은 평균 구역 방문 보상 `+0.054`(약 `10.8칸`), `Enemy`가 얻은 `+0.067`(약 `13.4칸`)은 각각 **자기 스폰 복도(`z = ±17.5 ~ ±25`, 폭 50m) 안의 `5×5m` 격자 칸 수**와 일치함.
  - ICM이 꺼진 상태에서 외곽 통로는 잠긴 상자 4개로 막히고 중앙 진입문 2개도 `22.7%` 확률로 동시 봉쇄되자, `+0.005`/칸 보상만으로는 좁은 문 돌파를 밀어주지 못해 **스폰 복도 좌우 왕복(국소 최적점)**에 고착됨.

### 21. `test_21` (2026-12-03 09:53 ~ 12:16, 142.3분)
- **변경점**:
  - [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs): 구역 방문 탐색 보상 제거(`arenaHalfSize = 25.0f` 유지), `spawnHorizontalJitter = 8.0m`, `maxEpisodeSteps = 6000`(120초) 유지
  - [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml): `Enemy`/`Player` ICM `curiosity` (`strength = 0.0012`, `gamma = 0.99`, `hidden = 128×2`, `lr = 3.0e-4`) 복구 (`max_steps = 10,000,000`)
  - 미니맵 관측(`Enemy 11 / Player 12`), 50% 랜덤 맵(`activeRatio = 0.5`), 상자 앞쪽 즉시 배치(`carryClearance = 0.8m`), 백지 1,000만 스텝 4병렬(`64환경`) 실행
- **결과**:
  - `Enemy`: `Extrinsic -0.500 -> -0.958` (`min=-1.000` @111만, `max=+1.000` @10만, `mean=-0.742`, 최종 50만 평균 `-0.923`, 1차 반격 `350~400만 -0.427`, 2차 반격 `800~900만 -0.694`) / `Curiosity 0.140 -> 0.013` (최종 50만 `0.009`) / **`Entropy 2.112 -> 1.951`** (`min=1.877` @953만)
  - `Player`: `Extrinsic -0.500 -> +0.917` (`min=-1.000` @10만, `max=+1.000` @111만, `mean=+0.516`, 최종 50만 평균 `+0.910`) / `Curiosity 0.122 -> 0.013` (최종 50만 `0.011`) / **`Entropy 2.112 -> 1.958`** (`min=1.691` @405만)
  - `Episode Length`: `1199.0 -> 312.1` (`min=174.2` @717만, `mean=539.0`, 최종 100만 평균 `274.3`, 최종 50만 평균 `248.9`)
  - **런타임 안정성**: 4개 워커 로그 합계 탈출 성공 **`18,088회`** (백지 10M 역대 최다), 예외/에러 `0회`
- **분석**:
  - 미니맵 `(x, z)`의 스텝당 변화량이 작아 우려했던 ICM 지름길 붕괴가 발생하지 않았고(`0~100만 Cur 0.09~0.12`), **`111만` 스텝 만에 첫 탈출(`+1.0`) 돌파**(`test_17` `550만` 대비 약 5배 단축).
  - `350~400만` 적 1차 반격(`E -0.427`, 체포율 ~29%) → `400~800만` 플레이어 회피·재확립(`Len 573 -> 288`) → `800~900만` 적 2차 반격(`E -0.694`, 40초 추격전) → `950~1,000만` 플레이어 25초 고속 탈출(95%) 굳힘으로 전개. Noisy-TV 0%, 양쪽 `Entropy ~1.95`로 매우 안정적이나 5초 대기+미니맵 비대칭으로 적이 완전 역전하기 전 1,000만 스텝이 종료됨.

---

## 현재 보상 및 환경 체계 (`test_21` 기준)

### 1. 외재적 보상 (`extrinsic`, `strength=1.0`, `gamma=0.99`)
| 이벤트 | 조건 / 호출 위치 | `Enemy` 보상 | `Player` 보상 | 비고 |
| :--- | :--- | :---: | :---: | :--- |
| **열쇠 획득** | [PlayerAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/PlayerAgent.cs#L58) (`OnKeyCollected`) | `0` | **`+0.5`** | 획득 시 7초간 플레이어 소리 발생 |
| **탈출 성공** | [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs#L581) (`OnPlayerEscaped`) | **`-1.0`** | **`+0.5`** | 열쇠 포함 플레이어 총 **`+1.0`** |
| **플레이어 체포** | [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs#L586) (`EndEpisodeByCatch`) | **`+1.0`** | **`-1.0`** | 즉시 에피소드 종료 |
| **제한 시간 초과** | [MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs#L591) (`OnEpisodeTimeout`, `6000`스텝) | **`-0.5`** | **`-0.5`** | 플레이어가 열쇠를 얻었으면 총합 `0.0` (120초) |
| **중간 보상 / 시간 감점** | - | `0` | `0` | 매 스텝 감점·시야·접근·구역 방문 보상 모두 없음 |

### 2. 내재적 보상 (`curiosity`, ICM) — [tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)
- **`Enemy`**: `strength = 0.0012` (`gamma = 0.99`, `hidden = 128 × 2`, `lr = 3.0e-4`) — 스폰 복도 탈출·공간 탐색 유도
- **`Player`**: `strength = 0.0012` (`gamma = 0.99`, `hidden = 128 × 2`, `lr = 3.0e-4`) — 120초 타임아웃 하에서 탐색·열쇠·탈출 유도

### 3. 핵심 환경 & 학습 설정
- **이동 속도**: `Enemy moveSpeed = 6.5` / `Player moveSpeed = 6.0`
- **초반 술래 대기**: `enemyPrepDuration = 5.0초` (대기 중 적 이동·상자 조작 불가)
- **스폰**: `randomizeSymmetricSpawn = false`, **`spawnHorizontalJitter = 8.0m`** (매 판 플레이어·적 X좌표를 `-8 ~ +8m` 독립 무작위 분산)
- **상자 설정**: `MovableBox.startLocked = true`, `unlockDuration = 3.0초`, **운반 중 마지막 이동 방향 앞쪽 즉시 배치 (`carryClearance = 0.8m`, 운반 중 벽·상자 물리 충돌 비활성화)**
- **랜덤 맵**: `MazeLayoutRandomizer` (경로탐색 BFS·대칭 페어링 제거, 매 에피소드 `RandomWalls` 12개 중 절반 `6개`·`RandomBoxes` 4개 중 절반 `2개` 무작위 활성화, `activeRatio = 0.5`)
- **소리**: `soundDuration = 7.0초` (열쇠 획득·상자 조작 시에만 발생)
- **센서/관측**: `m_RaysPerDirection = 16` (`33`개 레이, `m_SphereCastRadius = 0.4`, `obs_0 = 264`), **벡터 관측 `Enemy 11차원 / Player 12차원`** (기존 관측 + 미니맵 본인 로컬 위치 2차원 + 탈출문 2개 상대 위치 4차원, 열쇠 위치 제외), LSTM `memory_size = 256`
- **학습 파라미터**: `max_steps = 10,000,000` (Enemy/Player 동일), `batch_size = 512`, `buffer_size = 10,240`, `time_horizon = 256`, `lr = 3.0e-4 (constant)`, `beta = 2.0e-3 (linear)`, `epsilon = 0.2 (linear)`

---

## 다음 테스트(`test_22` 검토 방향)

- **1차 육안 검증**: Unity Editor에서 [Player.onnx](file:///c:/Users/qwer/Documents/unity/results/test_21/Player.onnx), [Enemy.onnx](file:///c:/Users/qwer/Documents/unity/results/test_21/Enemy.onnx)로 양쪽 통로 분산 활용·상자 앞쪽 즉시 배치·적 추격 동선 확인
- **이어받기 추가 학습 (`--initialize-from=test_21`)**: `test_17 -> test_18`과 동일하게 `test_21` 가중치를 이어받아 적의 추격·길목 차단 반격과 50:50 공방 수렴 유도 (필요 시 `enemyPrepDuration` `5초 -> 3초` 완화 병행 검토)

---

## 주요 수정 내역 (`test_06` 이후 ~ 현재)

### 1단계 (`test_06` -> `test_07` 준비)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: `EnemyTimeoutReward` `0.0f -> -0.5f`, `maxEpisodeSteps` `4500 -> 9000`
- **[EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs)**: 주석의 타임아웃 보상 표기 동기화
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: 씬 직렬화 `maxEpisodeSteps` `4500 -> 9000`
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `batch_size` `512 -> 1024`, `buffer_size` `4096 -> 20480`, `time_horizon` `128 -> 256`, `curiosity` 추가 (`strength: 0.02`, `gamma: 0.99`, `hidden_units: 128`, `num_layers: 2`)

### 2단계 (`test_07` -> `test_08` 준비, 커밋 `df8e7c6` 반영)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: `soundDuration` `3.0f -> 7.0f`, 초반 술래 대기 시간 `enemyPrepDuration = 5.0f` / `episodeElapsedTime` / `IsEnemyInPrepPhase` 추가
- **[MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs)**: `CanAct` 가드 및 `StopMovement()` 추가 (대기 중 이동·상자 조작 차단), `IsTargetInSight()`에 상자(`MovableBox`) 시야 차폐 검사 추가
- **[MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs)**: `BlocksLineOfSight(Ray, float)` 추가
- **[EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs)**: `CanAct` 오버라이드 (`!area.IsEnemyInPrepPhase`)
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: `soundDuration: 3 -> 7` 반영
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `curiosity.strength` `0.02 -> 0.003`, `beta` `5.0e-3 -> 3.0e-3`, `learning_rate_schedule: constant`, `beta_schedule: constant`, `epsilon_schedule: linear`

### 3단계 (`test_08` -> `test_09` 준비)
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `curiosity` 제거 (`extrinsic` 전용), `max_steps` `10,000,000 -> 5,000,000` (`threaded: true`는 CUDA 워커 스레드 장치 불일치 버그로 비활성화)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: 상한 있는 시야 보상 `UpdateSightRewards()` 추가 (적: 시야 유지 `+0.0005f/tick`, 상한 `+0.2f` / 플레이어: 적 시야 포착 후 `2.0초` 이탈 시 `+0.05f`, 쿨타임 `5.0초`, 상한 `+0.2f`, Prep 중 비활성, 에피소드 리셋 시 초기화)
- **[EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs), [PlayerAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/PlayerAgent.cs)**: 시야 보상 반영 주석 업데이트
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: `m_RaysPerDirection` `8 -> 16` (총 33개 레이, `obs_0 = 264`, 현재 씬 1개 `MazeArea` 기준 2개 센서 반영 — 기존 `136` 입력 `.onnx` 모델과 비호환)

### 4단계 (`test_09` -> `test_10` 준비)
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `batch_size` `1024 -> 512`, `buffer_size` `20480 -> 10240`, 초저강도 `curiosity` 재도입 (`strength: 0.0002`, `gamma: 0.99`, `hidden_units: 128`, `num_layers: 2`, `learning_rate: 3.0e-4`)

### 5단계 (`test_10` -> `test_11` 준비)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: 기존 시야 유지/이탈 보상(`UpdateSightRewards`)을 `UpdateChaseRewards()`로 교체 (적: 최단 거리 갱신 시 `0.005f/m` 최대 `+0.2f` / 플레이어: 적 시야 노출 시 `-0.0005f/tick` 최대 `-0.2f`)
- **[EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs), [PlayerAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/PlayerAgent.cs)**: 변경된 보상 규칙 주석 동기화
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `curiosity.strength` `0.0002 -> 0.0006` 상향

### 6단계 (`test_11` -> `test_12` 준비)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: `randomizeSymmetricSpawn = true` 추가 (50% 확률로 `Player`↔`Enemy` 스폰 위치 반전), `UpdateChaseRewards()` 제거, `PlayerTimeoutPenalty = 0.0f` / `EnemyTimeoutReward = 0.0f`로 변경
- **[MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs)**: `DefaultTimeStepPenalty = -0.0001f` 적용(`OnActionReceived` 내 매 스텝 감점, 9,000스텝 누적 `-0.90`), `InitialPose` 프로퍼티 및 `ResetPosition(InitialPose)` 오버로드 추가
- **[PlayerAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/PlayerAgent.cs), [EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs)**: `ResetPosition(InitialPose)` 시그니처 동기화 및 보상 규칙 주석 업데이트

### 7단계 (`test_12` -> `test_13`/`test_14` 반영)
- **[MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs)**: `DefaultTimeStepPenalty` 제거 (매 스텝 시간 감점 비활성화)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: `PlayerTimeoutPenalty = -0.5f`, `EnemyTimeoutReward = -0.5f` 복구
- **[EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs), [PlayerAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/PlayerAgent.cs)**: 타임아웃 페널티 반영 주석 동기화
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `curiosity.strength` `0.0006 -> 0.0015` 상향, `beta` `3.0e-3 -> 2.0e-3` 하향

### 8단계 (`test_14` -> `test_15` 반영)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: `enemyPrepDuration = 5.0f` 동기화 ([unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity) 16개 `MazeArea`와 21:36 빌드 모두 `5` 유지 상태였음)
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `max_steps` `5,000,000 -> 10,000,000`, `Enemy/Player curiosity.strength` `0.0015 -> 0.0012`, `beta_schedule` `constant -> linear` (`learning_rate_schedule: constant`, `epsilon_schedule: linear` 유지)

### 9단계 (`test_15` -> `test_16` 반영)
- **[MazeLayoutRandomizer.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeLayoutRandomizer.cs)**: `RandomWalls`(7개) 및 `RandomBoxes`(4개) 에피소드별 무작위 On/Off(30~70%), 벽-상자 겹침 제거, 2D 격자 BFS 연결성 검증 추가 (`enforceWallSymmetry = false`, `enforceBoxSymmetry = false`)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: `layoutRandomizer` 연동(`RandomWalls`/`RandomBoxes` 수집 및 에피소드 리셋 시 `ApplyForNextEpisode()` 호출), `randomizeSymmetricSpawn = false` (고정 스폰 복구)
- **[MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs)**: `ResetBox()` 내 `EnsureComponents()` 호출 및 비활성 상자 `SetIgnoreCollision` 안전 가드 추가
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: `m_SphereCastRadius` `0.25 -> 0.4`, 랜덤 벽/상자 배치 및 16개 `MazeArea` 복제 반영
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `Enemy` `max_steps` `15,000,000 -> 10,000,000` (`Player`와 통일)

### 10단계 (`test_16` -> `test_17` 반영)
- **[EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs)**: `Reset()` 기본 `moveSpeed` `6.5f` 설정
- **[MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs)**: `startLocked` 기본값 `true` 변경, 에디터 Scene 뷰 색상 즉시 반영(`OnValidate()` 및 Edit Mode `GetCurrentColor()`/`UpdateVisualState()` 보강)
- **[RandomWall_Material.mat](file:///c:/Users/qwer/Documents/unity/Assets/RandomWall_Material.mat)**: 랜덤 벽 전용 주황색 벽돌 머티리얼 추가
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: 좌우대칭 루프형 새 맵 적용(`RandomWalls` 12개, `RandomBoxes` 4개 보라/청록 색상, 상자 8개 `startLocked = 1`, `Enemy moveSpeed = 6.5`), 16개 `MazeArea` 복제 및 재빌드 반영

### 11단계 (`test_18` -> `test_19` 반영)
- **[MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs)**: 상자 운반 중 장애물 관통 방지(`preventObstacleClipping = true`, `ResolveCarryPosition`/`MoveAlongAxis`/`HasObstacleOverlap`, `BoxCastNonAlloc`·`OverlapBoxNonAlloc` 기반 X/Z축 분리 슬라이딩) 추가
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: 128개 `MovableBox` 전체에 `preventObstacleClipping = 1` 반영

### 12단계 (`test_19` -> `test_20` 반영)
- **[MazeLayoutRandomizer.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeLayoutRandomizer.cs)**: 경로탐색(BFS)·대칭 페어링·비율 범위·시드 풀 등 기존 알고리즘 코드를 전면 제거하고, 매 에피소드 후보 벽(`12개` 중 `6개`)과 후보 상자(`4개` 중 `2개`)의 정확히 절반(`activeRatio = 0.5`)만 무작위 활성화하는 로직으로 전면 교체
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: `maxEpisodeSteps` `9000 -> 6000` (180초 → 120초), 좌우 스폰 미세 분산(`spawnHorizontalJitter = 8.0m`, `InitialPose.WithOffset()`), 에피소드 내 `5×5m` 구역 방문 탐색 보상(`enableExplorationReward = true`, `+0.005`/칸, 상한 `+0.12`, 시작 칸·적 Prep 5초 제외), **`Awake()` 시 하위 `MovableBox`(및 누락 열쇠/문) 항상 자동 수집** 추가
- **[MovableBox.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MovableBox.cs), [MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs)**: `LastMoveDirection` 기반 상자 앞쪽 즉시 배치(`carryClearance = 0.8m`) 도입 및 운반 중 물리 충돌(`preventObstacleClipping`) 코드 제거
- **[MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs), [PlayerAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/PlayerAgent.cs), [EnemyAgent.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/EnemyAgent.cs)**: `AddMinimapObservations()` 추가 (양쪽 모두 본인 맵 로컬 위치 2차원 + 탈출문 2개 상대 위치 4차원, 열쇠 위치 제외 → `Player 6→12차원`, `Enemy 5→11차원`)
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `Enemy`/`Player` ICM `curiosity` 블록 제거 (`extrinsic` 전용), `max_steps = 10,000,000` 유지
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: `Boxes`(4개) + `RandomBoxes`(4개) 구성 확정 후 16개 `MazeArea` 재복제(총 128상자, `Player 12 / Enemy 11`, `activeRatio = 0.5`, `maxEpisodeSteps = 6000`) 및 `build/My project (1).exe` 재빌드 완료

### 13단계 (`test_20` -> `test_21` 반영)
- **[MazeArea.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeArea.cs)**: 구역 방문 탐색 보상(`UpdateExplorationRewards`, `enableExplorationReward` 등) 제거 및 미니맵 정규화용 `arenaHalfSize = 25.0f` 유지 (`spawnHorizontalJitter = 8.0m`, `maxEpisodeSteps = 6000` 유지)
- **[MazeAgentBase.cs](file:///c:/Users/qwer/Documents/unity/Assets/Scripts/MazeAgentBase.cs)**: `AddMinimapObservations()`의 반경 참조를 `area.arenaHalfSize`로 변경 (미니맵 `Player 12 / Enemy 11` 유지)
- **[tag_game.yaml](file:///c:/Users/qwer/Documents/unity/config/tag_game.yaml)**: `Enemy`/`Player` ICM `curiosity` (`strength: 0.0012`, `gamma: 0.99`, `hidden: 128×2`, `lr: 3.0e-4`) 재활성화 (`max_steps = 10,000,000` 유지)
- **[unity.unity](file:///c:/Users/qwer/Documents/unity/Assets/unity.unity)**: 16개 `MazeArea`에서 구역 방문 탐색 직렬화 필드 제거 및 `arenaHalfSize = 25` 반영, `build/My project (1).exe` 재빌드 후 `test_21` 학습 완료
