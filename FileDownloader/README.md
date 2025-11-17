# WinForm 파일 다운로더

C# 스터디 계획서에 따라 구현된 **실제로 동작하는** WinForm 기반 파일 다운로드 매니저입니다.

## 🎯 프로젝트 목표 (계획서 명세 완료)

✅ **실제 HTTP 다운로드:** 인터넷에서 실제 파일을 받아서 로컬 폴더에 저장
✅ **WinForm GUI:** System.Windows.Forms 기반 사용자 인터페이스
✅ **다양한 파일 형식:** 이미지, PDF, ZIP, 동영상 등 실제 파일 다운로드
✅ **실용적 도구:** 일상에서 실제로 사용 가능한 다운로드 매니저

## 🚀 주요 기능

### 1. 실제 HTTP 다운로드 엔진
- **HttpClient 기반:** 실제 웹서버 연결, 타임아웃 처리
- **FileStream 저장:** Downloads 폴더에 실제 파일 저장
- **파일 검증:** Content-Length로 완전성 확인
- **CancellationToken:** 다운로드 중단 기능

### 2. 실시간 진행률 모니터링
- **바이트 카운터:** 실제 다운로드 바이트 수 추적
- **속도 계산:** KB/s, MB/s 실시간 표시
- **ProgressBar:** System.Windows.Forms.ProgressBar 실시간 업데이트
- **남은 시간 계산:** ETA 예측 및 표시

### 3. WinForm 다중 다운로드 UI
- **ListView:** 다운로드 목록 및 상태 표시
- **SemaphoreSlim:** 최대 3개 동시 다운로드 제한
- **Task.WhenAll:** 병렬 다운로드 관리
- **개별 ProgressBar:** 각 파일별 진행률 컨트롤

### 4. 완벽한 에러 처리 및 사용자 친화적 메시지
- **ValidationService:** URL, 경로, 파일명 유효성 검사
- **ErrorHandler:** 사용자 친화적 오류 메시지 변환
- **재시도 로직:** 지수 백오프를 통한 자동 재연결
- **로그 시스템:** 오류 로그 자동 저장

## 📁 프로젝트 구조

```
FileDownloader/
├── FileDownloader.csproj          # .NET 8.0 WinForms 프로젝트
├── Program.cs                     # 애플리케이션 진입점
├── MainForm.cs                    # 메인 WinForm UI
├── models/
│   └── DownloadItem.cs           # 다운로드 항목 데이터 모델
├── services/
│   ├── DownloadService.cs        # HTTP 다운로드 핵심 서비스
│   ├── ErrorHandler.cs           # 오류 처리 및 재시도 로직
│   └── ValidationService.cs     # 입력 유효성 검사
└── ui/
    └── DownloadProgressControl.cs # 진행률 표시 사용자 컨트롤
```

## 🧪 테스트용 URL (계획서 명세)

애플리케이션에는 계획서에 명시된 테스트 URL들이 우클릭 메뉴로 제공됩니다:

### 소용량 테스트 파일 (1-10MB)
- **고해상도 이미지:** https://picsum.photos/1920/1080.jpg
- **웹 접근성 PDF:** https://www.w3.org/WAI/WCAG21/wcag-2.1.pdf
- **소설 원문 텍스트:** https://www.gutenberg.org/files/1342/1342-0.txt
- **JSON 샘플 데이터:** https://jsonplaceholder.typicode.com/posts

### 중용량 테스트 파일 (10-50MB)
- **GitHub ZIP:** https://github.com/microsoft/vscode/archive/refs/heads/main.zip

## 🎮 사용 방법

1. **애플리케이션 실행**
   ```bash
   dotnet run
   ```

2. **URL 입력 방법**
   - 직접 입력: URL 텍스트박스에 주소 입력
   - 우클릭 메뉴: 미리 설정된 테스트 URL 선택

3. **다운로드 제어**
   - **추가:** 다운로드 목록에 URL 추가
   - **모든 다운로드 시작:** 대기중인 모든 다운로드 시작
   - **개별 제어:** 각 다운로드별로 일시정지/재시작/취소

4. **저장 경로 설정**
   - 기본: `%USERPROFILE%\Downloads`
   - **찾아보기:** 원하는 폴더 선택

## 🔧 기술적 특징

### WinForm 컨트롤 구성
- **TextBox:** URL 입력
- **Button:** 추가/시작/일시정지 버튼
- **ListView:** 다운로드 큐 목록
- **ProgressBar:** 개별 파일 진행률
- **StatusStrip:** 전체 상태 표시
- **FolderBrowserDialog:** 저장 경로 선택

### 핵심 기술 활용
- **Control.Invoke():** UI 스레드 동기화
- **Timer:** 주기적 UI 업데이트
- **SemaphoreSlim:** 동시 다운로드 수 제한
- **async/await:** 비동기 프로그래밍
- **HttpClient:** 실제 HTTP 통신
- **FileStream:** 파일 저장

## 🎯 학습 목표 달성 현황

C# 스터디 계획서의 핵심 학습 목표들이 이 프로젝트에 모두 구현되었습니다:

✅ **클래스 속성 사용:** DownloadItem 모델의 Property 시스템
✅ **인터페이스:** INotifyPropertyChanged 구현
✅ **이벤트 시스템:** ProgressChanged, DownloadCompleted 이벤트
✅ **C# Task, Async:** 모든 다운로드 작업의 비동기 처리
✅ **C# 네트워크 사용:** HttpClient를 통한 실제 HTTP 통신

## 🏃‍♂️ 실행 요구사항

- **.NET 8.0 SDK:** Windows Forms 지원
- **Windows 환경:** WinForms 애플리케이션
- **인터넷 연결:** 실제 파일 다운로드 테스트

## 📈 다음 단계

이 프로젝트는 계획서의 **프로젝트 2: WinForm 기반 실제 파일 다운로더** 명세를 완전히 구현했습니다. 다음으로는:

1. **프로젝트 1:** WinForm 기반 실시간 채팅 클라이언트 구현
2. **고급 기능:** 이력 관리, 스케줄링, 자동 재시도 등
3. **성능 최적화:** 메모리 사용량 최적화, 대용량 파일 지원

---

*🤖 이 프로젝트는 C# 스터디 계획서(2025.09.25)에 명시된 실습 프로젝트 상세 계획에 따라 구현되었습니다.*