# 카드 연출

카드의 `presentation`은 선택 사항입니다. 비어 있으면 기존 효과 처리만 실행합니다. 연출은 게임 효과를 실행하거나 피해량을 바꾸지 않습니다.

## 구성

`CardPresentation`에 `beforeImpact`와 `afterImpact` 단계 목록을 지정합니다. 손패의 카드는 먼저 `CardUsingArea`로 이동한 뒤 앞 연출, 기존 카드 효과, 뒤 연출 순으로 실행합니다. 이 과정에서는 사용 영역에 머물며, 뒤 연출까지 끝난 후 버림·소멸·지속 카드 흡수 애니메이션을 실행합니다. X 코스트의 효과 반복 횟수는 유지하며, 연출은 카드 사용당 한 번 실행합니다. 지속 카드의 등록/즉시 효과는 같은 경계에서 실행하고, 이후 턴의 효과에는 사용 연출을 반복하지 않습니다.

각 단계는 공유 설정 에셋이고 실행 상태는 `CardPresentationContext`가 보관합니다. 이동 대상은 플레이어/적 중 선택합니다. 누락된 Visual은 건너뛰므로 게임 효과는 계속 동작할 수 있습니다.

## 단계

- `MoveVisualPresentationStep`: 기준 위치에 상대적인 이동과 Z 회전. `relativeToSize`이면 오프셋은 표시 크기의 비율입니다. `(0, 0)`과 회전 0으로 복귀합니다.
- `WaitPresentationStep`: 지정한 시간만큼 대기합니다.
- `PlaySpritePresentationStep`: `UISpriteAnimation`을 한 번 재생하며 완료를 기다릴 수 있습니다. 연출 종료 시 이전 재생 상태를 복원합니다.
- `SpawnVfxPresentationStep`은 선택한 Visual에 효과 프리팹을 생성합니다. `Fit To Actor Frame`으로 본체 프레임에 대한 상대 위치·크기를 지정하고, `Behind Actor`로 본체 뒤에 배치할 수 있습니다. 피해 판정은 행동 효과에서 처리합니다.
- `ProjectilePresentationStep`: 플레이어/적의 Visual 사이를 이동하는 효과입니다. 도착 후 원래 카드 효과가 실행되도록 앞 연출에 배치할 수 있습니다.
- `PlaySoundPresentationStep`은 `Sfx Id` 또는 직접 지정한 클립으로 2D 효과음을 재생합니다. `Wait For Completion`을 끄면 나머지 연출과 겹쳐 재생합니다. 기본 재생은 연출 정리 시 종료합니다. `Finish Playing After Presentation`을 켜면 공용 재생기에서 재생하므로 연출 종료나 씬 전환 뒤에도 클립이 끝까지 이어집니다.

## 에셋 설정

Project 창의 Create > Card > Presentation 메뉴에서 정의와 단계 에셋을 만들고 카드의 Presentation 필드에 연결합니다. 공통 단계를 여러 연출에서 재사용할 수 있습니다. 기본 근접 연출은 `Assets/CardPresentations/Melee.asset`에 제공하며, 각 카드에 명시적으로 연결해야 합니다. 기존 카드는 자동으로 근접 카드로 분류하지 않습니다.

예제는 `ProjectDN/Setup Card Presentation Examples`로 생성합니다. 기존 `GeneratedArt/Soldier/Fire-v2`의 시트를 Sprite로 가져와 사격 연출을 만듭니다. 군인 시작 덱의 꿈 기본 공격 카드에 연출이 비어 있을 때만 사격 예제를 연결합니다. 이미 지정한 연출이나 예제 설정은 덮어쓰지 않으며, 씬·프리팹을 교체하지 않습니다.

### 군인 사격음

군인 사격음은 모노 PCM 48 kHz·16-bit WAV를 사용합니다. 길이는 0.65초이며 원본 피크는 −8.50 dBFS, RMS는 −26.17 dBFS입니다. [Unity 적용 WAV](../Assets/Audio/Battle/soldier-fire-realistic.wav) · [원본 녹음 및 라이선스 · Joseph Sardin, CC0](https://bigsoundbank.com/shot-of-winchester-magnum-xtr-s0397.html)

`SoldierFire`의 `Before Impact` 배열은 `FireSprite` → `FireImpact`(0.1초 대기) → `FireSound` 순서입니다. 총구 섬광이 시작할 때 재생하며, `Wait For Completion`을 꺼서 피해와 뒤 연출이 이어집니다. 기본 공격·재충전과 각 강화 카드가 이 연출을 공유합니다. 저격과 강화 저격은 `SoldierSnipe`에서 기존 사격음과 저격 추가음을 재생합니다. 속사와 강화 속사는 피해 효과 실행 전에 전용 추가음을 재생합니다. [사격 연출](../Assets/CardPresentations/SoldierFire.asset) · [저격 연출](../Assets/CardPresentations/SoldierSnipe.asset) · [총구 섬광 프레임](../GeneratedArt/Soldier/Fire-v2/animation.json)

`FireSound`는 `SfxLibrary`의 `SoldierFire` 클립을 사용하고 `Finish Playing After Presentation`을 켭니다. 공용 `GameSfx`에서 `PlayOneShot`으로 재생하며, 처치 후에도 잔향이 이어지고 Effects 음량 설정을 따릅니다. [사격음 단계](../Assets/CardPresentations/Steps/FireSound.asset) · [효과음 라이브러리](../Assets/Resources/SfxLibrary.asset)

2026-11-26 Unity 6000.0.85f2에서 처치 직후 사격음이 재생 중이며 효과음 0% 설정이 재생기에 적용되는 것을 확인했습니다. [사격음 재생 테스트](../Assets/Tests/Editor/CardUsePresentationFlowTests.cs#L79)

## 실행과 정리

기존 `BattleManager`의 카드 효과 코루틴이 실제 효과를 담당합니다. 연출 단계는 효과를 직접 호출하지 않습니다. 연출이 끝나거나 중단되면 위치/회전과 스프라이트 재생 상태를 복원하고 카드에 묶인 임시 효과와 소리를 정리합니다. 캐릭터 레이아웃 변경에는 기준 위치와 일시적인 연출 오프셋을 합성합니다. 체력 UI와 상태 UI는 이동하지 않습니다.

체력 변화 숫자는 앞 연출 뒤 실제 효과가 HP를 변경할 때 표시합니다. 지속·지연 효과로 HP가 바뀌는 경우에도 같은 표시를 사용하며, 뒤 연출과 후속 효과는 숫자가 떠오르는 동안 이어집니다. [체력 변화 숫자 연출](CharacterPresentation.md#체력-변화-숫자-연출)

기존 `UISpriteAnimator.SetAnimation`은 반복 재생을 유지합니다. `Play(animation, false)`는 한 번 재생 후 마지막 프레임에서 정지합니다.

## 적 행동 연출

`EnemyAction`의 `Presentation`에도 같은 연출 에셋을 지정할 수 있습니다. 적 차례 배너가 사라지면 앞 연출 → 행동 효과 → 뒤 연출 순서로 실행합니다. 이후 다음 행동 예고를 갱신하고 플레이어 턴으로 진행합니다. 복합 행동은 하위 행동에 지정한 연출도 순서대로 기다립니다. 연출이 비어 있으면 기존 행동 효과를 즉시 실행합니다. 직접 호출하는 `EnemyAction.Execute`는 연출 없는 게임 규칙 처리용이며, 연출을 포함하려면 `ExecuteRoutine` 또는 적의 턴 실행 경로를 사용합니다. [턴 전환 배너](CharacterPresentation.md#턴-전환-배너)

적 근접 돌진은 행동 에셋의 `Presentation` 필드에서 프리셋을 지정합니다.

- **기본형**은 화면 오른쪽의 적이 살짝 뒤로 물러났다가 스프라이트 너비의 8%만큼 왼쪽으로 돌진하며 3° 기울어집니다. 공격 효과를 적용한 뒤 잠깐 멈췄다가 원위치로 돌아옵니다. 기존 1층 적의 공용 기본 공격이 이 프리셋을 사용합니다. [기본 근접 공격](../Assets/CardPresentations/EnemyMelee.asset)
- **반동형**은 너비의 3.5%만큼 오른쪽으로 물러났다가 0.075초 동안 시작점에서 왼쪽으로 17% 지점까지 돌진합니다. 공격 효과를 적용하고 잠깐 멈춘 뒤 시작점을 오른쪽으로 2.5% 지나쳤다가 제자리에 안착합니다. 이동 내내 이미지 크기와 각도를 고정합니다. 두 프리셋은 각각의 이동 단계 에셋을 사용하며, 반동형은 행동의 `Presentation`에 지정해 적용합니다. [반동형 근접 공격](../Assets/CardPresentations/EnemyMeleeWithRecoil.asset)

접힌 종이병정 첫 공격은 기본형의 준비·돌진·복귀를 공유합니다. 복귀가 끝나면 공격 자세 전환을 재생하고, `Replace Idle After Action`과 `Idle After Action`으로 새 대기 자세를 유지합니다. 같은 방식으로 재봉거미의 실을 꿴 자세와 깨진 종의 충전 자세를 연결합니다. 기본형을 연결한 별도 예제도 있습니다. [종이병정 첫 공격](../Assets/Enemy/FoldedPaperSoldier/FoldedPaperSoldier_Attack_1.asset) · [기본형 예제](../Assets/Enemy/Examples/MeleeAttack.asset)

### 1층 적 행동에 연결한 효과음

| 행동 | 클립 |
|---|---|
| 접힌 종이병정 타격, 움직이는 빗자루 손잡이 타격 | [impact-hit.wav](../Assets/Audio/Battle/impact-hit.wav) |
| 움직이는 빗자루 쓸기 | [medium-wind-gust.wav](../Assets/Audio/Battle/medium-wind-gust.wav) |
| 잠긴 문지기 열린 돌풍 | [strong-wind-gust.wav](../Assets/Audio/Battle/strong-wind-gust.wav) |

위 네 행동은 연출 단계에서 클립을 직접 참조합니다. 기본형·반동형 근접 연출과 일부 적의 전용 연출은 돌진·휘두르기 단계에서 48번 근접음을 재생합니다. 재봉거미·슬라임·양철 나무꾼의 지정 행동은 실제 타격에 각각 바늘·액체·도끼 소리를 재생합니다. 중화기 카드는 피해 효과 실행 시점에 착탄음을 재생합니다. 공용 일반 피격음은 보류했습니다. [공격·사망 효과음 적용 범위](SoundEffectApplication.md#4477번-적용-내역)

깨진 종과 뒤집힌 모래시계는 강공격 준비와 발동에 각각 전용음을 사용합니다. 잠긴 문지기는 등장과 개방에 소리를 재생하며, 사망음은 닫힌 문과 열린 문 상태에 따라 바뀝니다. [주요 적 패턴 효과음](SoundEffectApplication.md#343번-적용-내역)

### 적 연출 검증

2026-11-29 Unity 6000.0.85f2에서 근접 프리셋 분리와 1층 패턴 검사 28/28이 통과했습니다. 이후 같은 슬라임 조우의 두 연출을 Unity에서 캡처하여 이동 거리·각도·반동과 원위치 복귀를 확인했습니다. 로컬 결과는 `.utmp/enemy-melee-separate/after.xml`, 비교 영상은 `.utmp/enemy-melee-comparison/side-by-side.gif`와 `side-by-side-slow.gif`입니다.

적이 비활성화되거나 전투가 종료되면 남은 연출과 대기 중인 공격을 중단합니다. 실행 코루틴을 정리할 때 원래 위치·회전·스프라이트 상태를 복원하며, 같은 적의 턴을 중복 실행하지 않습니다. 체력 UI와 상태 UI는 이동하지 않습니다.
