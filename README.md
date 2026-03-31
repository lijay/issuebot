# Project Specification: GitLab AI QA Bot

## 1. 專案概述 (Project Overview)
請使用 **.net 10 ASP.NET Core Web API** 建立一個 GitLab Webhook 處理服務。
此 Bot 的主要目的是自動化 QA 流程，攔截不合規的 Issue 狀態變更，並利用 LLM 審查新建立的 Bug 規格。

## 2. 技術棧 (Tech Stack)
* **Framework:** .net 10 (C#)
* **Web Framework:** ASP.NET Core Web API (Minimal APIs 或 Controllers 皆可)
* **GitLab API 串接:** 建議使用原生的 `HttpClient` 搭配 `System.Text.Json`，或合適的 NuGet 套件。
* **AI 串接:** 使用 `Microsoft.SemanticKernel` 或官方的 `OpenAI` SDK (支援 GPT-4o 或 Claude 3 呼叫)。
* **架構模式:** 必須實作依賴注入 (DI)，並將 Webhook 接收與實際處理邏輯切分（建議將處理邏輯放入 `BackgroundService` 或 `Channel<T>` 中非同步執行，避免 GitLab Webhook Timeout）。

## 3. 核心功能需求 (Core Features)

### 3.1 Webhook 接收端點 (Webhook Endpoint)
* 建立一個 `POST /api/webhook/gitlab` 端點。
* **安全驗證:** 必須建立一個 Middleware 或 Filter，驗證 HTTP Header 中的 `X-Gitlab-Token` 是否與 `appsettings.json` 中的設定值相符。

### 3.2 流程防禦機制 (State Enforcement - Rule 1)
* **觸發條件:** 監聽 GitLab Issue 的 `Update` 事件 (當 `object_kind` 為 `issue` 且 `action` 為 `update` 或 `close`)。
* **業務邏輯:**
    1.  檢查該 Issue 的 Labels 是否包含 `Bug` (或特定標籤)。
    2.  檢查觸發此事件的使用者 (User) 是否為該 Issue 的 `Author`。
    3.  如果觸發者 **不是** Author，且該 Issue 尚未包含 `Status::4-Verified` 標籤，但狀態被改為 `Closed`。
* **Bot 執行動作:**
    1.  呼叫 GitLab API 將該 Issue 狀態改回 `Reopened`。
    2.  呼叫 GitLab API 在該 Issue 下方新增 Comment：
        `"🤖 系統攔截：根據團隊規範，Bug 需由原開單者或 QA 驗證後方可關閉。已為您重新開啟此 Issue，請將標籤改為 Status::3-Ready for QA 交由 QA 驗證。"`

### 3.3 AI 規格審查 (AI Specification Reviewer - Rule 2)
* **觸發條件:** 監聽 GitLab Issue 的 `Open` 事件 (當 `object_kind` 為 `issue` 且 `action` 為 `open`)。
* **業務邏輯:**
    1.  提取該 Issue 的 `Title` 與 `Description`。
    2.  將內容發送給 LLM (系統提示詞需設定為：「你是一個嚴格的資深 QA。請檢查以下 Bug 描述是否包含『重現步驟(STR)』、『預期結果』與『實際結果』。若有缺失，請具體指出缺少了什麼；若都很完整，請回覆 'PASS'」)。
* **Bot 執行動作:**
    1.  若 LLM 回覆 'PASS'，則不進行任何動作。
    2.  若 LLM 點出缺失，呼叫 GitLab API 在該 Issue 下方新增 Comment，回覆 LLM 的建議內容，並加上前綴 `"🤖 AI 規格審查建議："`。

## 4. 防呆與邊界條件 (Edge Cases & Safeguards)
1.  **無限迴圈防禦 (Infinite Loop Prevention):** 最重要的一點！在任何處理邏輯的第一步，必須檢查觸發 Webhook 的 `user.username` 是否等於 Bot 自己的帳號名稱 (定義在設定檔中)。如果是，必須直接 `return` 略過，絕對不能對自己觸發的事件做出回應。
2.  **錯誤處理 (Error Handling):** 所有對外部 API (GitLab / LLM) 的呼叫必須有 `try-catch` 與重試機制 (Retry Policy，可使用 Polly)，並使用 `ILogger` 記錄詳細的錯誤日誌。

## 5. 初始專案生成要求
請為我生成這個 .net 10 專案的基礎結構，包含：
1. `Program.cs` (配置 DI 與 Middleware)
2. Webhook Controller 或 Endpoint 設定
3. 處理 GitLab Payload 的 Models (DTOs)
4. 處理 GitLab API 與 LLM API 的 Services 介面與實作
5. `appsettings.json` 的範例結構