# 효과음 적용 기록

[효과음 적용 계획](../효과음_적용_계획.md)의 번호를 따릅니다.

총 79개 항목 중 63개를 모두 적용했고, 53번은 금속 사망음만 적용했습니다. 나머지 15개 항목은 보류했습니다. `SfxLibrary`에는 기존 14개와 이번에 추가한 64개를 합쳐 78개 클립이 등록되어 있습니다. [효과음 라이브러리](../Assets/Resources/SfxLibrary.asset)

## 1번 적용 내역

| 번호 | 음원 | 적용 위치 |
| --- | --- | --- |
| 1 | 웹 후보 1번 `place_cards.wav` | `BattleManager.UseCardRoutine`에서 결제와 사용 판정이 끝난 카드가 사용 영역에 도착한 직후 재생합니다. 꿈·악몽의 공격·스킬·지속 카드와 X 코스트 카드가 이 경로를 공유합니다. |

### 외부 음원 편집 내역

- 1번은 themfish의 `place_cards.wav`를 사용했습니다. 공개 MP3에서 0.82–1.05초의 카드가 닿는 부분을 잘라 모노 PCM WAV로 변환하고, 양끝에 짧은 페이드를 적용한 뒤 피크를 −11 dBFS로 조정했습니다. 게임 배포 시 저작자·원본·라이선스와 편집 사실을 표시하는 음원입니다. [Freesound 원본](https://freesound.org/people/themfish/sounds/45816/) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)

## 3–43번 적용 내역

| 번호 | 항목 | 음원 | 재생 시점 |
| --- | --- | --- | --- |
| 3 | 방호막 상쇄 | 웹 후보 3번 | 플레이어 또는 적의 방호막이 공격 한 번을 상쇄하고 소모될 때 |
| 4 | 장전 | 웹 후보 3번 | 장전 카드와 매개체의 전투 시작·턴 시작 장전이 `AmmoSystem.Load`를 통해 현재 탄약을 실제로 늘릴 때 |
| 5 | 보급 | 보류 | — |
| 6 | 잠긴 문지기 개방 | 생성 효과음 | 생존한 문지기의 HP가 70% 미만이 된 뒤, 문 열기 애니메이션에서 열쇠가 열쇠구멍에 닿는 프레임에 재생합니다 |
| 7 | 깨진 종 강공격 준비 | 생성 효과음 | `BrokenBell_Special`의 충전 동작이 끝날 때 |
| 8 | 깨진 종 강공격 발동 | 생성 효과음 | `BrokenBell_Attack_1`에서 타격 VFX가 생성될 때 |
| 9 | 뒤집힌 모래시계 강공격 준비 | 생성 효과음 | `InvertedHourglass_Special_2`의 충전 동작이 끝날 때 |
| 10 | 뒤집힌 모래시계 강공격 발동 | 웹 후보 2번 | `InvertedHourglass_Attack`에서 모래 VFX가 생성될 때 |
| 11 | 코스트 부족 | 생성 효과음 | 꿈·악몽 카드의 실제 사용 시도가 코스트 부족으로 거절될 때 |
| 12 | 탄약 부족 | 생성 효과음 | 카드의 실제 사용 시도에서 요구 탄약을 충족하지 못하거나 차감에 실패할 때 |
| 13 | 상점 잔액 부족 | 생성 효과음 | 상점에서 카드 구매 또는 카드 제거를 시도했으나 골드가 부족할 때 |
| 14 | 저장 실패 | 생성 효과음 | 새 런 저장본 쓰기, 진행 체크포인트 검증·저장, 타이틀 복귀 시 저장, 종료 체크포인트 삭제가 실패할 때 |
| 15 | 복원 실패 | 생성 효과음 | 이어서 하기에서 저장본을 읽거나 런 상태 복원에 실패할 때 |
| 16 | 플레이어 턴 재개 | 생성 효과음 | 첫 턴과 이후 플레이어 턴에 턴 배너와 손패 이동이 끝나고 카드 입력이 가능해질 때 |
| 17 | 회복 | 생성 효과음 | 카드 등의 전투 회복, 승리 시 매개체 회복, 휴식 완료로 실제 HP가 오를 때 |
| 18 | 방어도 획득 | 생성 효과음 | 살아 있는 플레이어 또는 적이 `AddBlock`으로 양의 방어도를 얻을 때 |
| 19 | 버프 부여 | 웹 후보 2번 | 플레이어 또는 적에게 버프가 부여될 때, 또는 공격력 상승 효과가 상쇄 후 0이 아닌 공격력 보정치를 바꿀 때. 이미 활성화된 방호막의 재적용과 문지기의 잠김 상태는 제외 |
| 20 | 디버프 부여 | 생성 효과음 | 플레이어 또는 적에게 디버프가 추가되거나 기존 중첩·지속 값이 바뀔 때. 지속 카드 디버프 등록과 적용 후 0이 아닌 공격력 보정치를 바꾸는 공격력 감소도 포함 |
| 21 | 공격력 상승·감소 완전 상쇄 | 보류 | — |
| 22 | 가시 반격 | 생성 효과음 | 공격을 받은 캐릭터의 가시가 살아 있는 공격자에게 고정 피해를 줄 때 |
| 23 | 화상 피해 | 웹 후보 1번 | 살아 있는 대상에게 화상 중첩만큼 고정 피해가 들어갈 때 |
| 24 | 코스트 충전 | 생성 효과음 | 꿈·악몽 현재 코스트가 오르거나 잔여 코스트 이전·시작 매개체 효과로 게이지가 실제로 오를 때. 탄약 차감 실패 후 코스트 환급은 제외 |
| 25 | 탄창 확장 | 웹 후보 1번 | 카드의 전투 한정·지속 효과로 최대 탄약이 오를 때, 또는 시작·정예 승리·맵 보상의 매개체로 런 최대 탄약 보너스가 오를 때 |
| 26 | 지연 예약 | 생성 효과음 | 카드의 유효한 지연 효과가 전투 대기열에 등록될 때 |
| 27 | 승리 | 생성 효과음 | 보스전 이외의 전투에서 승리가 확정될 때 |
| 28 | 패배 | 생성 효과음 | 플레이어의 전투 패배가 확정될 때 |
| 29 | 보스 격파 | 웹 후보 1번 | 맵에서 선택한 보스전의 승리가 확정될 때 |
| 30 | 런 마무리 | 생성 효과음 | 마지막 전투·맵 노드의 완료가 확정되고 런이 `Completed` 상태에 들어갈 때 |
| 31 | 골드 획득 | 웹 후보 3번 | 전투·맵 이벤트 보상 처리에 성공하고 보유 골드가 실제로 오를 때 |
| 32 | 카드 획득 | 생성 효과음 | 전투 카드 보상 수령 또는 무료 상점 카드 획득이 확정될 때. 유료 구매에서는 34번 재생 |
| 33 | 매개체 획득 | 웹 후보 1번 | 시작 매개체, 정예 승리 보상, 맵 이벤트에서 매개체를 획득할 때. 최대 탄약 보너스가 오르면 25번 재생 |
| 34 | 골드 지불 | 웹 후보 1번 | 유료 상점 카드 구매 또는 카드 제거 결제가 저장될 때 |
| 35 | 카드 제거 | 생성 효과음 | 상점에서 카드 제거가 저장될 때. 유료 제거에서는 34번도 재생 |
| 36 | 카드 강화 | 웹 후보 3번 | 휴식 노드에서 강화 카드로 교체하고 저장하는 데 성공할 때 |
| 37 | 카드 집기 | 웹 후보 2번 | 손패 카드의 드래그를 시작할 때 |
| 38 | 카드 돌려놓기 | 웹 후보 2번 | 취소된 드래그의 복귀 연출이 끝나 카드가 손패의 원래 위치로 돌아올 때 |
| 39 | 카드 뽑기 | 웹 후보 3번 | 드로우 애니메이션을 시작할 때. 같은 소리의 재생 간격은 최소 0.08초 |
| 40 | 카드 버리기 | 웹 후보 1번 | 턴 종료 등 손패 폐기 또는 사용 후 버림 애니메이션을 시작할 때. 같은 소리의 재생 간격은 최소 0.08초 |
| 41 | 덱 섞기 | 생성 효과음 | 전투 시작 시 두 장 이상인 덱을 섞거나 드로우 더미가 비어 두 장 이상의 버림 더미를 섞을 때. 후자의 연속 재생 간격은 최소 0.08초 |
| 42 | 카드 흡수 | 생성 효과음 | 사용한 지속 카드가 흡수 위치로 이동하며 사라지는 애니메이션을 시작할 때 |
| 43 | 카드 소멸 | 웹 후보 2번 | 사용한 카드가 제자리에서 소멸하는 애니메이션을 시작할 때 |

2번 공용 일반 피격음은 보류했습니다. 중화기 착탄이나 재봉거미의 연타처럼 타격에 이미 소리가 붙은 경우, 공용음을 추가하면 소리가 겹치고 공격별 타격감이 흐려질 수 있습니다. 방어 충돌·소진과 방호막 상쇄는 각각의 전용음을 사용합니다.

### 외부 음원 편집 내역

3·10·19·23·25·38·39·43번은 제공해 주신 MP3 파일을 사용했습니다. 4·29·31·33·34·36·37·40번은 Freesound의 공개 HQ MP3 미리보기를 사용했습니다. 모두 44.1 kHz, 16비트 모노 PCM WAV로 변환하고 양끝에 짧은 페이드를 적용했습니다. 범위는 편집에 사용한 입력 파일 기준입니다.

| 번호 | 외부 음원·저작자 | 라이선스 | 사용 구간 | 목표 피크 |
| --- | --- | --- | --- | --- |
| 3 | [Shield Block Shortsword · SectionSound](https://pixabay.com/sound-effects/film-special-effects-shield-block-shortsword-143940/) | Pixabay Content License | 0–0.76초 | −10 dBFS |
| 4 | [Handgun_Reload.wav · ken788](https://freesound.org/people/ken788/sounds/386744/) | CC0 1.0 | 0.07–0.61초 | −11 dBFS |
| 10 | [Sand Transition · DRAGON-STUDIO](https://pixabay.com/sound-effects/sand-transition-451861/) | Pixabay Content License | 0.93–2.48초 | −9 dBFS |
| 19 | [Power Up Sparkle 1 · floraphonic](https://pixabay.com/sound-effects/film-special-effects-power-up-sparkle-1-177983/) | Pixabay Content License | 0–0.95초 | −14 dBFS |
| 23 | [Burn Flesh 01 · u_xjrmmgxfru](https://pixabay.com/sound-effects/film-special-effects-burn-flesh-01-266302/) | Pixabay Content License | 0.19–0.98초 | −11 dBFS |
| 25 | [Inserting Magazine · morganpurkis, 게시 계정 freesound_community](https://pixabay.com/sound-effects/film-special-effects-inserting-magazine-80639/) | Pixabay Content License | 0–0.65초 | −12 dBFS |
| 29 | [Music: Orchestral Victory Fanfare · Sheyvan](https://freesound.org/people/Sheyvan/sounds/470083/) | CC BY 4.0 | 전체 | −11 dBFS |
| 31 | [Coin Bag Pickup Drop.wav · ralph.whitehead](https://freesound.org/people/ralph.whitehead/sounds/565699/) | CC0 1.0 | 0–1.10초 | −12 dBFS |
| 33 | [Gem Sparkle · Qvantor](https://freesound.org/people/Qvantor/sounds/878614/) | CC0 1.0 | 전체 | −12 dBFS |
| 34 | [Purchase Ka-Ching · Qvantor](https://freesound.org/people/Qvantor/sounds/878619/) | CC0 1.0 | 전체 | −13 dBFS |
| 36 | [Fantasy UI Stinger - Magical Level Up 02 · TommasoMotteran](https://freesound.org/people/TommasoMotteran/sounds/854024/) | CC BY 4.0 | 0–2.15초 | −12 dBFS |
| 37 | [PickupCard02 · SilverDubloons](https://freesound.org/people/SilverDubloons/sounds/817548/) | CC0 1.0 | 전체 | −16 dBFS |
| 38 | [Playing card place down on table 1 · ZapSplat](https://www.zapsplat.com/music/playing-card-place-down-on-table-1/) | ZapSplat Standard License | 전체 | −17 dBFS |
| 39 | [Board game playing card remove, slide out from pile of cards 1 · ZapSplat](https://www.zapsplat.com/music/board-game-playing-card-remove-slide-out-from-pile-of-cards-1/) | ZapSplat Standard License | 전체 | −16 dBFS |
| 40 | [slap-cards.wav · themfish](https://freesound.org/people/themfish/sounds/45821/) | CC BY 4.0 | 전체 | −16 dBFS |
| 43 | [Magical Sparkle Whoosh · DJARTMUSIC](https://pixabay.com/sound-effects/film-special-effects-magical-sparkle-whoosh-298750/) | Pixabay Content License | 0.96–2.55초 | −15 dBFS |

- **CC BY 4.0** 29·36·40번을 게임과 함께 배포할 때 저작자, 원본과 라이선스 링크, 구간 편집·페이드·피크 조정·모노 변환 등 해당 변경 사항을 표시합니다. [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- **CC0 1.0** 4·31·33·34·37번의 출처 표기는 선택 사항입니다. [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)
- **Pixabay Content License** 출처 표기는 선택 사항이며, 음원 자체를 독립 상품이나 다운로드용 파일로 재배포할 수 없습니다. [Pixabay 라이선스 요약](https://pixabay.com/service/license-summary/)
- **ZapSplat Standard License** 38·39번을 Basic 계정으로 내려받았다면 배포 시 ZapSplat 출처 표기가 필요합니다. 크레딧에 `Sound effects obtained from https://www.zapsplat.com`을 넣을 수 있습니다. 음원의 독립 재배포는 금지됩니다. [ZapSplat Standard License](https://www.zapsplat.com/license-type/standard-license/) · [출처 표기 안내](https://www.zapsplat.com/how-to-credit-us/)

## 44–77번 적용 내역

| 번호 | 항목 | 음원 | 재생 시점과 적용 위치 |
| --- | --- | --- | --- |
| 44 | 속사 추가 음향 | 생성 효과음 | 속사 기본·강화 카드의 연출에서 실제 효과를 실행하기 전에 한 번 재생합니다. |
| 45 | 저격 추가 음향 | 생성 효과음 | 저격 기본·강화 카드의 총구 섬광 이후 기존 사격음과 함께 재생합니다. |
| 46 | 철갑탄 추가 음향 | 보류 | 기존 연출을 사용합니다. |
| 47 | 중화기 착탄 | 웹 후보 2번 | 박격포 포격·폭격 요청·로켓 발사기·고사포 포격·전차 지원의 기본·강화 카드가 실제로 피해 효과를 실행할 때 재생합니다. 지연 공격은 착탄 시점에 재생합니다. |
| 48 | 근접 휘두르기 | 웹 후보 1번 | 기본·반동형 근접 공격의 돌진 단계와 접힌 종이병정·허수아비·움직이는 빗자루·침대 시트 유령·양철 나무꾼의 별도 휘두르기 단계에서 재생합니다. 후보 2번은 별도 보관했습니다. |
| 49 | 재질별 타격 · 바늘 | 생성 효과음 | 재봉거미 바늘 찌르기의 각 타격에 한 번씩 재생합니다. |
| 50 | 재질별 타격 · 액체 | 웹 후보 3번 | 슬라임의 일반 공격과 부식액 분사의 타격에 재생합니다. |
| 51 | 재질별 타격 · 도끼 | 웹 후보 2번 | 양철 나무꾼의 도끼 던지기와 내려찍기 타격에 재생합니다. |
| 52 | 재질별 사망 · 종이·천 | 웹 후보 2번 | 접힌 종이병정·허수아비·침대 시트 유령의 사망 애니메이션을 시작할 때 재생합니다. |
| 53 | 재질별 사망 · 금속·돌 | 금속에 웹 후보 1번 | 양철 나무꾼과 깨진 종의 사망 애니메이션을 시작할 때 재생합니다. 돌 사망음은 보류했습니다. |
| 54 | 잠긴 문지기 닫힌 상태 사망 | 웹 후보 3번 | 문 열기가 끝나기 전의 닫힌 상태 사망 애니메이션에서 재생합니다. |
| 55 | 잠긴 문지기 열린 상태 사망 | 웹 후보 2번 | 실제 문 열기를 완료한 뒤의 열린 상태 사망 애니메이션에서 재생합니다. |
| 56 | 경로 진행 | 웹 후보 1번 | 전투 보상 처리 또는 비전투 노드 완료의 저장이 성공해 진행이 확정될 때 재생합니다. 런이 끝나는 경우 30번을 사용합니다. |
| 57 | 미지 공개 | 웹 후보 3번 | 안개가 걷히며 미지 노드의 카드가 확정 결과로 바뀌는 순간 재생합니다. |
| 58 | 매개체 발견 | 웹 후보 2번 | 고정 매개체 노드나 미지 결과로 발견 패널을 처음 열고 체크포인트가 저장될 때 재생합니다. |
| 59 | 안개 전환 | 웹 후보 1번 | 타이틀에서 맵, 맵에서 전투로 넘어갈 때 공용 안개가 화면을 덮기 시작하는 순간 재생합니다. |
| 60 | 선택 표시 | 생성 효과음 | 군인 슬롯, 보상 카드, 멀리건 카드, 강화·제거 대상 카드가 선택될 때 재생합니다. |
| 61 | 일반 확정 | 생성 효과음 | 모험 시작, 이어서 하기, 저장을 마친 맵 경로 선택, 옵션 표시 설정 적용, 멀리건 확정에 재생합니다. 경로 진행·획득·런 종료에는 해당 결과음을 우선합니다. |
| 62 | 창 열기 | 웹 후보 2번 | 튜토리얼·옵션·종료 확인, 캐릭터 선택과 덱 미리보기, 전체 덱·뽑기/버림 더미·카드 상세, 보상 선택과 새 상점·휴식·이벤트 패널 열기에 사용합니다. |
| 63 | 창 닫기 | 웹 후보 1번 | 사용자가 튜토리얼·옵션·덱·카드 더미·카드 상세를 닫거나 캐릭터 덱 미리보기를 닫을 때 재생합니다. |
| 64 | 뒤로 | 웹 후보 1번 | 캐릭터 선택에서 뒤로, 종료 확인 취소, 해상도 목록 취소, 강화 비교에서 목록으로 돌아가기, 카드 보상 건너뛰기, 일부 선택 해제, 패배 후 타이틀 복귀에 재생합니다. |
| 65 | 기타 UI 클릭 | 생성 효과음 | 튜토리얼 이전·다음, 보상 꿈·악몽 선택, 해상도 목록 열기·선택, 전체 화면 체크박스 조작에 재생합니다. 기존 전용 클릭 연결을 우선합니다. |
| 66 | 기타 UI 호버 | 생성 효과음 | 휴식, 상점의 나가기·카드 제거, 튜토리얼 이동·닫기, 캐릭터 선택의 시작·뒤로, 덱 닫기, 이벤트·매개체·보상의 일반 버튼과 구매·강화 비교·멀리건 확정·패배 후 복귀 버튼에 적용합니다. 기존 전용 호버를 우선합니다. |
| 67 | 잠긴 문지기 등장 | 웹 후보 3번 | 새 문지기 조우가 저장되고 전환 안개가 걷힌 뒤, 전투 시작 시 짧게 재생합니다. |
| 68–76 | 적별 세부 연출 | 보류 | 사용처 후보는 아래 표를 참조합니다. |
| 77 | 깨진 종 울림 | 생성 효과음 | 강공격과 별도인 기본 울림 공격(`BrokenBell_Attack_2`)의 타격에 재생합니다. |

### 외부 음원 편집 내역

58번은 제공해 주신 WAV를 사용했습니다. 나머지는 Freesound의 공개 HQ MP3를 44.1 kHz, 16비트 모노 PCM WAV로 변환했습니다. 각 음원의 양끝에는 짧은 페이드를 적용했습니다.

| 번호 | 외부 음원·저작자 | 라이선스 | 사용 구간 | 목표 피크 |
| --- | --- | --- | --- | --- |
| 47 | [Synthesized Explosion · Qvantor](https://freesound.org/people/Qvantor/sounds/879282/) | CC0 1.0 | 0–1.35초 | −12 dBFS |
| 48 | [Clean fast Swoosh.aiff · Danjocross](https://freesound.org/people/Danjocross/sounds/507466/) | CC0 1.0 | 0.22–0.56초 | −15 dBFS |
| 50 | [Water splash · nilbul](https://freesound.org/people/nilbul/sounds/404829/) | CC0 1.0 | 0–0.55초 | −14 dBFS |
| 51 | [Wood - Chopping 1 snappy · ldezem](https://freesound.org/people/ldezem/sounds/386224/) | CC0 1.0 | 0–0.46초 | −11 dBFS |
| 52 | [Cloth Rip Fast · Rudmer_Rotteveel](https://freesound.org/people/Rudmer_Rotteveel/sounds/591195/) | CC0 1.0 | 0.035–0.44초 | −12 dBFS |
| 53 금속 | [Fall debris (crash) · xkeril](https://freesound.org/people/xkeril/sounds/703248/) | CC0 1.0 | 0.045–1.17초 | −12 dBFS |
| 54 | [Door Smash 3 · qubodup](https://freesound.org/people/qubodup/sounds/218888/) | CC0 1.0 | 0.68–2.15초 | −11 dBFS |
| 55 | [Echo Collapse · zenosounds](https://freesound.org/people/zenosounds/sounds/877697/) | CC BY 4.0 | 0–1.56초 | −13 dBFS |
| 56 | [Footsteps in Gravel · petebuchwald](https://freesound.org/people/petebuchwald/sounds/273354/) | CC0 1.0 | 1.46–2.20초 | −16 dBFS |
| 57 | [Magical Airy Transition-Riser · mikiko850](https://freesound.org/people/mikiko850/sounds/848208/) | CC BY 4.0 | 전체 | −17 dBFS |
| 58 | [Sparkling Gem Collect 03 · SFXMint](https://sfxmint.com/sounds/gem-collect-03) | CC0 1.0 | 전체 | −15 dBFS |
| 59 | [Short Wind/Air Woosh · NIKOKnecht](https://freesound.org/people/NIKOKnecht/sounds/569109/) | CC0 1.0 | 전체 | −19 dBFS |
| 62 | [UI Pop-up Open · Qvantor](https://freesound.org/people/Qvantor/sounds/878253/) | CC0 1.0 | 전체 | −18 dBFS |
| 63 | [UI Pop-up Close · Qvantor](https://freesound.org/people/Qvantor/sounds/878252/) | CC0 1.0 | 전체 | −18 dBFS |
| 64 | [UI Button Sound (Cancel / Back / Exit) · Nomagician](https://freesound.org/people/Nomagician/sounds/833628/) | CC0 1.0 | 전체 | −18 dBFS |
| 67 | [Stone Slab Door Grinding · NahuelMartinez](https://freesound.org/people/NahuelMartinez/sounds/844329/) | CC0 1.0 | 5.10–7.38초 | −12 dBFS |

- 55·57번은 CC BY 4.0입니다. 배포할 때 저작자, 원본과 라이선스 링크, 해당 변경 사항을 표시합니다. [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- 48번 웹 후보 2번은 `Large sword swing`의 공개 HQ MP3를 편집 없이 `GeneratedAudio/SfxAuditions/extras`에 보관했습니다. CC BY 4.0입니다. [원본](https://freesound.org/people/Squirrel_404/sounds/737748/) · [보관 파일](../GeneratedAudio/SfxAuditions/extras/48-2-large-sword-swing.mp3)

## 검증

- 2026-12-01 Unity 6000.0.85f2에서 테스트 프로세스만 음소거해 관련 검사 174/174가 통과했습니다. 카드 사용과 재생 시점, 방호막·장전, 1층 적 연출, 저장된 보상 화면 복원, UI·턴 종료를 포함합니다. 로컬 결과는 `.utmp/sfx-rollout-final-verified.xml`입니다.
- 적용한 새 효과음 64개의 WAV와 `.meta` GUID, 라이브러리 항목, 수정한 연출·카드·적 에셋의 참조를 확인했습니다. 맵 골드 획득, 거래 저장 실패·재시도 시 재생, 빌드에서의 실제 재생과 음량 균형, 연속 카드 뽑기·버리기 소리의 겹침은 후속 확인 항목입니다.

## 출처 표기

이번 적용분 중 크레딧 대상 8개는 프로젝트 최상위에 정리했습니다. Freesound CC BY 4.0 음원 6개와 ZapSplat 음원 2개입니다. [외부 효과음 크레딧](../ThirdPartyCredits.txt)

이전 적용분 중 아래 외부 음원은 모두 CC0 1.0이며, 배포 시 출처 표기 의무가 없습니다. [Creative Commons CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)

| Unity 클립 | 원본 |
| --- | --- |
| `soldier-fire-realistic.wav` | [Shot of Winchester Magnum XTR · Joseph Sardin](https://bigsoundbank.com/shot-of-winchester-magnum-xtr-s0397.html) |
| `sfxmint-sword-break-08-trimmed.wav` | [Snapping Sword Break 08 · SFXMint](https://sfxmint.com/sounds/sword-break-08) |
| `end-turn-stamp.wav` | [Stamp · kermite607](https://freesound.org/people/kermite607/sounds/362624/) |
| `card-hover-contact.wav` | [Contact1.wav · BMacZero](https://freesound.org/people/BMacZero/sounds/96127/) |

## 적용하지 않은 항목

- 계획에서 보류한 항목은 2번 일반 피격, 5번 별도 보급음, 21번 공격력 완전 상쇄, 46번 철갑탄 추가 음향, 68–76번 적별 세부 연출, 78번 모래음, 79번 녹슬음 면역입니다.
- 53번은 금속 사망음만 적용했고, 돌 사망음은 요청에 따라 보류했습니다.
- 48번의 두 번째 웹 후보는 후보 목록 폴더에 보관했습니다.

### 68–76번의 후보 사용처

후보 사용처는 아래 기록을 유지하며, 9개 모두 적용을 보류했습니다.

| 번호 | 비교할 적용 시점 |
| --- | --- |
| 68 | 접힌 종이병정의 자세 전환·타격, 허수아비의 할퀴기, 침대 시트 유령의 덮치기 |
| 69 | 등불 나방과 잉크 까마귀가 공격을 위해 날아오르거나 돌진할 때 |
| 70 | 잉크 까마귀가 먹물을 뿌리기 전에 소리를 낼 때 |
| 71 | 움직이는 빗자루가 바닥을 쓸 때 솔이 바닥에 닿는 순간 |
| 72 | 재봉거미가 바늘을 준비하거나 공격 뒤에 실을 꿸 때 |
| 73 | 재봉거미의 솔기 뜯기 행동에서 가위가 닫히는 순간 |
| 74 | 양철 나무꾼이 도끼를 들어 올리거나 관절을 꺾어 기름을 바를 때 |
| 75 | 슬라임이 돌진하려 몸을 늘리거나 부식액을 분사할 때 |
| 76 | 가시꼬리 도마뱀이 물기 전에 위협할 때 |

[1층 적 행동 계획](../1층_적_행동_패턴_계획.md)
