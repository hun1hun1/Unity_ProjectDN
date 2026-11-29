# 적 프리팹과 전투 화면

구성 확인일은 2026-11-30입니다.

맵에서 선택한 전투 데이터의 적 프리팹을 BattleScene에 생성한다. 이미지·애니메이션·캐릭터 HP와 상태창은 프리팹에 포함하고, 전투 화면 공통 행동 예고는 생성한 적에 다시 연결한다.

## 현재 구성

- 기본 적 프리팹은 `Assets/Prefabs/Enemy/Slime.prefab`이다.
- 전투 데이터: `Assets/MapData/NormalEncounter.asset`의 `Enemy Prefab`
- 생성 위치: BattleScene의 `EnemyArea/EnemySpawnRoot`
- 생성과 전투 대상 연결: `BattleManager.ConfigureEncounter()`
- 맵에서 선택한 전투 적용: `RunBattleBridge`

슬라임·허수아비·도마뱀과 신규 적 9종의 프리팹에 `BattleCharacterPresentation`과 `UISpriteAnimator`를 연결했다. 적은 실루엣에 따라 Small·Normal·Large 프로필을 선택하고 공용 전투 HUD를 사용한다. 깨진 종은 Small, 접힌 종이병정은 Normal, 양철 나무꾼은 Large를 사용한다. 프리팹의 기본 `Behavior_Test` 참조는 단독 실행에 쓰이며, 런에서 조우가 설정되면 해당 적의 전용 행동을 적용한다. [신규 적 스프라이트와 대기 애니메이션](CharacterPresentation.md#신규-적-스프라이트와-대기-애니메이션)

1층에는 전반부 일반 4종, 후반부 일반 5종, 엘리트 전용 3종의 프리팹을 각 조우 풀에 연결했다. 허수아비는 후반부 일반 조우에 등장한다. 13번 보스 조우는 `LockedGatekeeper.prefab`을 사용한다. 잠긴 문지기에는 왼쪽을 향한 대기 애니메이션과 Large 크기 프로필을 연결했다. [1층 조우 목록](MapSystem.md#조우-순서) · [보스 조우 에셋](../Assets/MapData/FirstFloorBossEncounter.asset)

## 사망 모션 연결

1층 적 프리팹 13종의 `BattleCharacterPresentation`에 기본 사망 애니메이션을 지정했다. `Assets/CharacterPresentation/Animations/<적 이름>Defeat.asset`은 각 적의 `Defeat.png`에서 분할한 16프레임을 참조한다. 잠긴 문지기는 문 열기를 끝낸 뒤부터 단계 에셋에 지정한 24프레임 열린 사망 모션을 사용한다. 사망 모션이 끝나면 보상창이 표시된다. [적별 동작과 재생 시간](CharacterPresentation.md#적-사망-모션) · [문지기 단계 에셋](../Assets/Enemy/LockedGatekeeper/LockedGatekeeper_HealthPhase.asset)

## 다른 적 추가

1. `Slime.prefab`을 복제하거나 Prefab Variant를 만든다.
2. 프리팹의 `Visual`에 적 이미지를 지정한다. 대기 스프라이트 시트를 Unity에서 분할하여 `UISpriteAnimation`을 만들고 `BattleCharacterPresentation`의 대기 애니메이션으로 연결한다. 사망 모션이 있으면 사망용 `UISpriteAnimation`을 별도로 만들고 같은 컴포넌트의 `Defeat Animation`에 지정한다. [캐릭터 아트 연결](CharacterPresentation.md#inspector에서-크기와-ui-교체)
3. 프리팹 루트에는 `RectTransform`과 `Enemy`가 있어야 한다. 현재 화면은 Canvas 기반이므로 외형에는 uGUI Image를 사용한다. 기본 프리팹은 생성 영역을 채우는 루트와 비율 유지 이미지로 구성되어 있다.
4. HP·방어도·상태 UI는 프리팹 내부 참조로 유지한다. 프리팹의 `Action UI`에는 씬 오브젝트를 연결하지 않는다. 전투 화면의 공통 행동 예고는 생성 시 연결된다.
5. `Create → Map → Battle Encounter`로 전투 데이터를 만들고 `Enemy Prefab`, `Behavior`, `Enemy Max HP`, `Gold Reward`를 지정한다.
6. 사용할 층의 `FloorMapDefinition` 전투 풀에 전투 데이터를 등록한다. 노드에 선택된 전투 데이터와 프리팹은 전투 화면에서도 그대로 사용한다.

전투 데이터의 HP와 행동 설정이 해당 전투의 기준이다. 1층 적의 HP와 행동을 바꾸려면 [1층 에셋](../Assets/MapData/FirstFloor.asset)의 `Normal Battles`, `Late Normal Battles`, `Elite Battles`, `Boss Battles`에서 해당 조우를 열어 `Enemy Max HP`와 `Behavior`를 수정한다. 1층 조우 13개는 최대 HP 50과 적별 전용 행동 목록을 사용한다. 선택한 전투 데이터를 인스턴스에 먼저 적용한 뒤 활성화하고, 행동별 공격·자세 전환 연출은 각 행동의 `Presentation`에서 재생한다. [적 행동 연출](CardPresentations.md#적-행동-연출)

루트는 공통 생성 영역 안에서 배치하고, 외형의 별도 이동·확대가 필요하면 시각 요소를 자식으로 구성하여 그 자식에 애니메이션을 적용할 수 있다. HP UI까지 함께 움직이게 할지는 프리팹 구조에서 결정한다.

## 생성과 교체

`RunBattleBridge`가 BattleManager의 전투 초기화 전에 선택한 전투를 전달한다. 새 적을 비활성 상태에서 생성하여 전투 데이터를 적용하고, 이전 적은 즉시 비활성화한 뒤 제거한다. BattleManager의 대상과 사망 이벤트, 상태·행동 예고 연결을 새 적으로 바꾼 후 활성화한다.

맵이 적을 선택한 뒤 BattleScene에서 다시 적을 추첨하지 않는다. 생성한 인스턴스에 전투 상태를 보관하며 프리팹 원본이나 공유 전투 데이터를 수정하지 않는다.

기존 전투 데이터에서 `Enemy Prefab`이 비어 있으면 씬에 배치한 적에 HP·행동만 적용하는 기존 방식도 유지한다. BattleScene 단독 실행 시에는 기본 적 프리팹 인스턴스를 사용한다.

## 에디터 설정 도구

`ProjectDN → Setup Enemy Prefabs`는 누락된 기본 프리팹과 생성 위치를 만들고 기존 BattleScene과 일반 전투 데이터를 연결한다. 기존 프리팹이 있으면 덮어쓰지 않으며, 이미 지정한 일반 전투의 프리팹도 유지한다. 씬·프리팹은 Unity Editor API로 작성한다.

행동 선택 방식은 [적 행동 패턴](EnemyBehaviors.md), 맵과 전투 데이터 연결은 [맵 시스템](MapSystem.md)을 참고한다.

## 검증 범위

2026-11-25 Unity 6000.0.85f2에서 조우별 프리팹과 사망 시트 연결, 실제 전투 씬의 재생과 승리 보상 순서를 검사했다. [적 사망 모션 검증](CharacterPresentation.md#적-사망-모션-검증)

2026-11-17 Unity 6000.0.85f2에서 접힌 종이병정·재봉거미·뒤집힌 모래시계의 실제 전투 생성과 대기 애니메이션, 캐릭터 표시 관련 검사가 11/11 통과하였다. 결과는 로컬 `.utmp/generated-enemy-prefab-test.xml`에 있다. 1층 조우 풀 배치와 복원은 [맵 시스템의 검증 기록](MapSystem.md#2026-11-17-1층-적-배치)을 참고한다.

`EnemyPrefabTests`에서 직렬화 참조, 선택한 프리팹과 HP 적용, 사망 이벤트 교체, 생성 위치 누락, 프리팹 없는 기존 데이터, 실제 맵·전투·보상 왕복, Animator 재생과 반복 생성 시 이전 적 제거, 활성화 전 전투 설정 적용을 검사한다. 그래픽을 사용하는 테스트에서는 `.utmp/enemy-prefabs/battle.png`에 실제 전투 화면도 저장한다.

Unity 6000.0.77f1에서 전체 EditMode 테스트 392/392 통과, 실패·건너뛰기 0개를 확인하였다. 이 중 프리팹 검사는 8개이며, 기존 적 행동 패턴 11개와 함께 그래픽을 켠 실행에서도 통과하였다. 실제 Play Mode 진입과 Animator 재생·보상 후 맵 복귀를 검사했으며, 1280×720 전투 화면에서 적 이미지·HP·행동 예고를 확인하였다. 전체 결과는 `.utmp/enemy-prefabs/full.xml`, 그래픽 실행 결과는 `.utmp/enemy-prefabs/verified.xml`에 기록하였다. 실행 파일 빌드는 수행하지 않았다.
