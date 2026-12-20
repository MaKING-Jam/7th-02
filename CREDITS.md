# CREDITS

**커튼 콜 (CURTAIN CALL)** · 2팀 CLAP OR DIE · 제7회 메이킹잼 (2026.12.18 ~ 2026.12.20)

## 팀

| 이름 | GitHub | 역할 | 담당 |
|---|---|---|---|
| 박정현 | [dynebuck](https://github.com/dynebuck) | 기획 · 팀장 | 게임 기획, 스테이지 설계, 일정 관리, 발표 |
| 김나은 | [naeun0825](https://github.com/naeun0825) | 프로그래머 | 라이프 3개 · 피격 · 무적 · 게임오버, 적 AI |
| 최수연 | [sunny6312](https://github.com/sunny6312) | 프로그래머 | 플레이어 · WASD 이동, 타일맵 스테이지 배치, 출구 · 스테이지 전환 |
| 최은별 | [dmsquf03](https://github.com/dmsquf03) | 프로그래머 | 마이크 박수 인식 (Space 대체), 파동 · 벽 드러내기, 적에게 박수 위치 전달, 감도 보정 |

## 그래픽

게임에 들어간 캐릭터, 타일, 벽, UI, 타이틀 이미지는 생성형 AI로 만든 뒤 팀이 크기 맞춤과 가공을 해서 사용했습니다. 외부 그래픽 에셋은 사용하지 않았습니다.

## 폰트

| 폰트 | 제작 | 라이선스 | 출처 |
|---|---|---|---|
| Mona12, Mona12 Bold | Monad ABXY | SIL Open Font License 1.1 | https://monadabxy.com/ |
| 카페24 클래식타입 (Cafe24 ClassicType) | 카페24 (Cafe24 Corp.) | 카페24 무료 폰트, 상업적 이용 가능 | https://fonts.cafe24.com |
| Liberation Sans | Red Hat (Unity TextMesh Pro 기본 포함) | SIL Open Font License 1.1 | Unity TextMesh Pro |

## 사운드 · 음악

프롤로그 노래(루시앙노래프롤로그.mp3)를 뺀 모든 효과음과 배경음악은 [Pixabay](https://pixabay.com/)에서 받았습니다. 라이선스는 [Pixabay Content License](https://pixabay.com/service/license-summary/)이며, 상업적 이용이 가능하고 출처 표기는 필수가 아닙니다.

**배경음악**

| 게임 내 파일 | 사용 위치 |
|---|---|
| 어두운배경음악_증폭.wav | 기본 배경음악 (원본 어두운배경음악.mp3의 볼륨과 음색을 조절한 편집본) |
| 진엔딩.mp3 | 진엔딩 배경음악 |

**노래 (생성형 AI)**

| 게임 내 파일 | 사용 위치 | 출처 |
|---|---|---|
| 루시앙노래프롤로그.mp3 | 프롤로그 루시앙의 노래 | [Suno](https://suno.com/) AI로 생성 |

**효과음**

| 게임 내 파일 | 사용 위치 |
|---|---|
| 박수소리.mp3 | 박수 입력 |
| 박수파동소리_증폭.wav | 박수 파동 (원본 박수파동소리.mp3의 볼륨을 키운 편집본) |
| 다침소리.mp3 | 피격 |
| 적마주침따라옴.mp3 | 적 조우 · 추격 |
| 문여는소리.mp3 | 출구 문 열림 |
| 막내림올림.mp3 | 스테이지 클리어 · 엔딩 막 연출 |
| 종이소리.mp3 | 편지 획득 |
| 경찰사이렌.mp3 | 진엔딩 연출 |
| 유령성불_편집.wav | 진엔딩 유령 성불 (원본 유령성불.mp3의 일부를 잘라 볼륨을 키운 편집본) |
| 박수갈채.mp3 | 진엔딩 박수갈채 |
| 루시앙환호.mp3 | 루시앙 환호 |
| 대사효과음_증폭.wav | 대사 창 글자 출력 (원본 대사효과음.mp3의 볼륨을 키운 편집본) |
| 숨소리노말엔딩_증폭.wav | 숨소리 (원본 숨소리노말엔딩.mp3의 볼륨을 키운 편집본) |

## 생성형 AI 사용

| 분야 | 도구 |
|---|---|
| 코드 | Claude (Anthropic), ChatGPT (OpenAI) |
| 아트 | Gemini (Google), Claude (Anthropic), ChatGPT (OpenAI) |
| 음악 | Suno (프롤로그 노래 1곡) |

AI는 개발 과정에서만 사용했고, 게임 실행 중에는 사용하지 않습니다. 자세한 내용은 [AI_DISCLOSURE.md](AI_DISCLOSURE.md)를 참고하세요.

## 사용 엔진

Unity 2022.3 (2D URP)
