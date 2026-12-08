# 커밋 컨벤션

이 저장소는 [Conventional Commits 1.0.0](https://www.conventionalcommits.org/ko/v1.0.0/) 형식을 따른다. 표준 타입에 더해, 이 저장소의 Unity 에셋 폴더에 대응하는 Unity 타입을 쓴다.

**커밋 훅으로 검사하지 않는다.** 기존 이력(`[REFACTOR] ...` 형식)과 기존 스크립트는 이 규칙을 따르지 않으므로, 형식은 작성자가 지키고 도구로 강제하지 않는다.

## 메시지 형식

```
<type>[(scope)][!]: <description>

[body]

[footer]
```

- **type**: 아래 표의 타입 중 하나. 소문자 영문으로 쓴다.
- **scope** (선택): 변경 범위를 영문 소문자로 괄호 안에 쓴다. 예: `feat(map)`, `fix(store)`
- **!** (선택): 하위 호환이 깨지는 변경이면 콜론 앞에 붙인다. 예: `refactor(map)!: ...`
- **description**: 한국어로 쓰고 끝에 마침표를 찍지 않는다. 예: `맵 생성에 seed 주입 추가`
- **body** (선택): 헤더 다음 빈 줄 하나를 두고 한국어로 무엇을 왜 바꿨는지 쓴다.
- **footer** (선택): 하위 호환이 깨지면 `BREAKING CHANGE: <설명>`을 쓴다.

`Merge `, `Revert "`, `fixup! `, `squash! `, `amend! `로 시작하는 git 자동 메시지는 그대로 둔다.

## 표준 타입

| 타입 | 해당하는 변경 | 예시 |
|---|---|---|
| `feat` | 새 기능이나 게임플레이 동작 추가. 스크립트와 함께 프리팹·씬·데이터가 바뀌어도 기능 하나를 이루면 `feat`으로 묶는다 | `feat(map): 트리 구조 맵 생성 추가` |
| `fix` | 버그 수정. 잘못된 동작, 예외, 잘못 연결된 참조 | `fix(remove): 제거 화면에서 강화 카드가 일반 카드로 보이는 문제 수정` |
| `docs` | 문서만 변경. `Docs/`, README, `AGENTS.md`, `CLAUDE.md`, 코드 주석만 고친 경우 | `docs: 커밋 컨벤션 문서 추가` |
| `style` | 동작이 바뀌지 않는 코드 서식 변경 | `style: 맵 스크립트 들여쓰기 정리` |
| `refactor` | 동작을 바꾸지 않는 코드 구조 변경. 이름 변경, 클래스 분리, 중복 제거 | `refactor(map): 노드 데이터와 버튼 표시 분리` |
| `perf` | 성능 개선이 목적인 코드 변경 | `perf(map): 노드 오브젝트 풀 재사용` |
| `test` | 테스트 코드 추가·수정 | `test(map): 대량 생성 규칙 위반 검사 추가` |
| `build` | 빌드·패키지·Unity 버전 변경. `Packages/manifest.json`, `packages-lock.json`, `ProjectVersion.txt` | `build: Unity 6000.3.22f1로 업그레이드` |
| `ci` | CI 설정 변경 (`.github/workflows/`) | `ci: 빌드 워크플로 추가` |
| `chore` | 그 밖의 저장소 관리. `.gitignore`, `.gitattributes`, `.editorconfig` 등 | `chore: editorconfig 컨벤션 규칙 추가` |
| `revert` | 이전 커밋 되돌리기 | `revert: 트리 맵 생성 되돌림` |

## Unity 타입

에셋만 바뀐 커밋은 바뀐 폴더에 대응하는 타입을 쓴다.

| 타입 | 폴더 | 해당하는 변경 | 예시 |
|---|---|---|---|
| `scene` | `Assets/01_Scenes` | 씬 추가·수정 | `scene: 맵 씬 노드 배치 영역 조정` |
| `art` | `Assets/03_Images` | 스프라이트, 배경, 아이콘 등 이미지 | `art(card): 강화 카드 일러스트 교체` |
| `audio` | `Assets/04_Sounds` | 음악, 효과음 | `audio: 상점 배경음 교체` |
| `prefab` | `Assets/05_Prefabs` | 프리팹 추가·수정 (이펙트 프리팹 `05_Prefabs/Effects` 포함) | `prefab(map): 노드 버튼 프리팹 수정` |
| `data` | `Assets/06_Data` | ScriptableObject, 카드·이벤트·몬스터 데이터, 수치 조정 | `data(card): 염력손아귀 코스트 조정` |
| `settings` | `Assets/Settings`, `ProjectSettings/` | 렌더 파이프라인 에셋, 품질·입력·태그·레이어 등 프로젝트 설정 | `settings: 해상도 설정 변경` |
| `asset` | 외부 에셋: `Dark - Complete Horror UI`, `MagicArsenal`, `Modern GDR - Free icons pack`, `NoobGameDev`, `SkymonIconPackFree`, `TextMesh Pro`, `Plugins`, `Fonts` | 외부 에셋·플러그인 추가·업데이트·제거 | `asset: UniTask 업데이트` |

## 판단이 애매한 경우

- **여러 폴더가 함께 바뀐 경우**: 서로 관련 없으면 커밋을 나눈다. 기능 하나를 이루면 목적에 맞는 표준 타입 하나로 묶는다.
- **스크립트(`Assets/02_Scripts`)**: Unity 타입이 없다. 목적에 따라 `feat`, `fix`, `refactor`, `perf`, `style`, `test`를 쓴다.
- **외부 에셋 때문에 설정이 바뀐 경우**: 에셋 커밋(`asset`)과 설정 커밋(`settings`)을 나누고, 설정 커밋을 뒤에 둔다.
- **Unity 버전 업그레이드로 씬·프리팹이 재직렬화된 경우**: 기능 변경과 섞지 않고 `build` 커밋 하나에 함께 넣는다.
