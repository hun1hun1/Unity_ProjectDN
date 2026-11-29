# 적 행동 복합 아이콘 원본

기존 검·방패·디버프 이미지를 참고해 built-in imagegen으로 제작한 투명 PNG입니다. 각 조합은 분리된 나열 대신 중앙에서 겹치는 하나의 표식으로 구성했습니다.

| 조합 | 원본 | 최종 프롬프트 |
|---|---|---|
| 공격 + 방어 | [attackBlock-v1.png](attackBlock-v1.png) | [prompt](attackBlock-v1-prompt.txt) |
| 공격 + 디버프 | [attackDebuff-v1.png](attackDebuff-v1.png) | [prompt](attackDebuff-v1-prompt.txt) |
| 방어 + 디버프 | [blockDebuff-v1.png](blockDebuff-v1.png) | [prompt](blockDebuff-v1-prompt.txt) |
| 공격 + 방어 + 디버프 | [attackBlockDebuff-v1.png](attackBlockDebuff-v1.png) | [prompt](attackBlockDebuff-v1-prompt.txt) |
| 공격 + 버프 | [attackBuff-v1.png](attackBuff-v1.png) | [prompt](attackBuff-v1-prompt.txt) |
| 방어 + 버프 | [blockBuff-v1.png](blockBuff-v1.png) | [prompt](blockBuff-v1-prompt.txt) |
| 디버프 + 버프 | [debuffBuff-v1.png](debuffBuff-v1.png) | [prompt](debuffBuff-v1-prompt.txt) |
| 공격 + 방어 + 버프 | [attackBlockBuff-v1.png](attackBlockBuff-v1.png) | [prompt](attackBlockBuff-v1-prompt.txt) |
| 공격 + 디버프 + 버프 | [attackDebuffBuff-v1.png](attackDebuffBuff-v1.png) | [prompt](attackDebuffBuff-v1-prompt.txt) |
| 방어 + 디버프 + 버프 | [blockDebuffBuff-v1.png](blockDebuffBuff-v1.png) | [prompt](blockDebuffBuff-v1-prompt.txt) |
| 공격 + 방어 + 디버프 + 버프 | [attackBlockDebuffBuff-v1.png](attackBlockDebuffBuff-v1.png) | [prompt](attackBlockDebuffBuff-v1-prompt.txt) |

검은 좌상단을 향합니다. 방패는 뒤, 검은 중간, 디버프 표식은 앞에 배치하며 각 구성 요소의 실루엣을 남겼습니다. 기존 단일 아이콘 3종은 상위 폴더의 `*-v1-256x256.png`를 그대로 사용합니다.

[단일 버프 원본](../buff-v1.png)은 초록색 돌 화살표가 위를 향하며, [생성 프롬프트](../buff-v1-prompt.txt)는 같은 폴더에 있습니다. 버프와 디버프를 함께 쓰는 조합은 초록색 위쪽 화살표를 우상단에, 보라색 아래쪽 화살표를 좌하단에 배치합니다.

공격·방어·디버프의 게임용 아이콘 7종은 기존 GUID를 사용합니다. 1층 행동에는 단독 버프, 공격 + 버프, 방어 + 버프, `?` 아이콘도 직접 연결했습니다. 나머지 버프 조합은 제작 원본으로 보관합니다. Unity에서는 최대 256 해상도로 임포트하며, `ProjectDN > Import Generated Enemy Action Icons` 메뉴는 공용 7종을 재적용합니다. [게임용 아이콘](../../../Assets/Images/UI/EnemyActions) · [아이콘 연결 방식](../../../docs/EnemyActions.md#조합별-아이콘)
