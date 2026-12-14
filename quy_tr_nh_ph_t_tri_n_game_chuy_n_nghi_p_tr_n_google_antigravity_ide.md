# Quy trình Phát triển Game Chuyên nghiệp trên Google Antigravity IDE

Tài liệu này cung cấp kiến trúc hệ thống, quy tắc vận hành và quy trình sản xuất hoàn chỉnh để biến **Google Antigravity IDE** kết hợp cùng **Unity (C#)** thành một studio phát triển game tiêu chuẩn thương mại.

---

## 1. Kiến trúc Ngữ cảnh (Context Engineering) — Nền móng sống còn

Các dự án game do AI hỗ trợ thường gặp hiện tượng trôi ngữ cảnh (*context rot*) khi quy mô vượt quá vài nghìn dòng code. Thay vì dồn toàn bộ yêu cầu vào khung chat, hãy thiết lập bộ tài liệu nguồn trong thư mục gốc dự án để mọi Agent tự động đọc và tuân thủ xuyên suốt vòng đời sản phẩm.

### Cấu trúc thư mục chuẩn của dự án
```text
ProjectRoot/
├── GEMINI.md                 # Quy chuẩn code C#, quy tắc an toàn Unity, kiến trúc bắt buộc
├── PROJECT_BLUEPRINT.md      # Kiến trúc hệ thống, vòng lặp gameplay (Core Loop), State Machine
├── design.md                 # Game Design Document (GDD), thông số cân bằng, định hướng UI/UX
└── .agents/
    ├── rules/                # Ràng buộc cứng (cấm sửa thô file .unity/.prefab, chuẩn tối ưu FPS)
    ├── skills/               # Bộ kỹ năng chuyên biệt (Unity C#, Shader Graph, Ink narrative)
    └── workflows/            # Quy trình lặp lại (tạo tính năng mới, profiling, fix bug)
```

### Vai trò của từng tài liệu cốt lõi
* **`GEMINI.md` (Luật bất biến):** Quy định rõ chuẩn đặt tên (Naming Conventions), kiến trúc hướng sự kiện (*Event-driven*), cấm sử dụng `GameObject.Find()` hoặc nhồi logic nặng vào `Update()`, và bắt buộc tách biệt dữ liệu khỏi hành vi.
* **`PROJECT_BLUEPRINT.md` (Bản đồ kỹ thuật):** Liệt kê danh sách các Manager, luồng dữ liệu giữa các hệ thống và cấu trúc thư mục `Assets/`. Trước khi thêm tính năng mới, Agent phải đối chiếu file này để xác định vị trí đặt script và các sự kiện cần kết nối.
* **`design.md` (Tài liệu thiết kế game - GDD):** Chứa thông số chi tiết về cơ chế chiến đấu, công thức tính sát thương, hệ thống tiến trình (progression), bảng thông số vật phẩm và định hướng phong cách nghệ thuật (Art Direction).

---

## 2. Kết nối Hệ sinh thái MCP & Định tuyến Đa Mô hình

Sức mạnh cốt lõi của Antigravity nằm ở khả năng điều phối các công cụ bên ngoài thông qua giao thức **MCP (Model Context Protocol)** và phân bổ đúng mô hình AI cho từng loại tác vụ.

### Tích hợp MCP chuyên dụng cho Game
1. **Unity MCP Server:**
   * Kết nối Antigravity trực tiếp với Unity Editor.
   * Cho phép Agent đọc cây phân cấp đối tượng (*Hierarchy*), bắt lỗi *Console* theo thời gian thực, kiểm tra thông số trên *Inspector* và tự động kích hoạt *Play Mode* để nghiệm thu tính năng mà không cần copy-paste log thủ công.
2. **Blender MCP:**
   * Tự động hóa khâu dựng khối (*Greyboxing*), tối ưu số lượng đa giác (*mesh decimation*), chuẩn hóa hệ trục tọa độ (từ `Z-up` của Blender sang `Y-up` của Unity).
   * Giữ nguyên cấu trúc UV/Material và xuất thẳng tệp `.fbx` hoặc `.glb` vào thư mục `Assets/Models/`.

### Chiến lược phân bổ mô hình (Multi-Model Routing)

| Giai đoạn / Tác vụ | Nhóm mô hình phù hợp | Cách vận hành trong Antigravity |
| :--- | :--- | :--- |
| **Thiết kế kiến trúc, GDD, phân tích bug sâu** | Mô hình suy luận mạnh (Gemini 4 Argon, Claude Opus) | Dùng lệnh `/grill-me` để AI phỏng vấn ngược lại bạn, sau đó xuất `Implementation Plan`. Bôi đen và để lại nhận xét trực tiếp trên Artifact để chốt thiết kế trước khi viết code. |
| **Triển khai các hệ thống độc lập song song** | Mô hình cân bằng tốc độ & độ chính xác (Claude Sonnet, Gemini 4 Hydrogen) | Dùng lệnh `/swarm` để chia nhỏ kế hoạch cho các sub-agent chạy đồng thời: Agent Gameplay, Agent UI/UX, và Agent Audio/VFX. |
| **Sinh dữ liệu, viết Shader, refactor nhanh** | Mô hình tốc độ cao (Gemini 4 Neon, Gemini 3.8 Flash) | Xử lý các tác vụ lặp lại, tinh chỉnh thông số vật liệu, viết kịch bản hội thoại hoặc tạo Editor Script tiện ích. |

---

## 3. Kiến trúc Code Unity C# Chuẩn Studio

Để mã nguồn dễ mở rộng, không bị xung đột khi nhiều Agent cùng chỉnh sửa và đạt hiệu năng cao, hãy áp dụng 4 nguyên tắc kiến trúc sau:

1. **Data-Driven với `ScriptableObject`:**
   * Toàn bộ chỉ số vũ khí, vật phẩm, kẻ địch, công thức chế tạo và kênh sự kiện (*Event Channels*) đều lưu trữ dưới dạng `ScriptableObject`.
   * Cho phép tinh chỉnh cân bằng game trực tiếp trong Inspector ngay cả khi đang chạy thử (*Play Mode*) mà không cần chỉnh sửa code.
2. **Tách biệt cốt truyện bằng Ink (`inkle/ink`):**
   * Với các tựa game có hệ thống hội thoại phân nhánh hoặc nhiệm vụ nhiều kết thúc, toàn bộ kịch bản được viết độc lập bằng ngôn ngữ **Ink** (`.ink`).
   * Mã nguồn C# chỉ đóng vai trò đọc biến trạng thái từ *Ink Runtime* và kích hoạt các sự kiện tương ứng trong thế giới game.
3. **Phân tách module bằng Assembly Definitions (`.asmdef`):**
   * Chia dự án thành các assembly độc lập: `Game.Core`, `Game.Gameplay`, `Game.UI`, `Game.Narrative`, và `Game.Editor`.
   * Giảm đáng kể thời gian biên dịch (compile) của Unity và ngăn chặn tuyệt đối việc AI gọi chéo hàm bừa bãi giữa tầng giao diện (UI) và tầng vật lý.
4. **Quy tắc bảo vệ Scene & Prefab:**
   * Cấm Agent tự ý chỉnh sửa văn bản thô bên trong các tệp `.unity` hoặc `.prefab` (rất dễ làm hỏng cấu trúc YAML của Unity).
   * Mọi thao tác dựng Scene hoặc gắn Component tự động phải được thực hiện thông qua **C# Editor Scripts** đặt trong thư mục `Assets/Editor/`.

---

## 4. Nâng tầm "Game Feel", Đồ họa & UI/UX

Một tựa game có cơ chế hay nhưng thiếu phản hồi giác quan vẫn mang lại cảm giác thô cứng. Hãy yêu cầu AI hoàn thiện đủ 4 lớp trải nghiệm sau:

* **Chuyển động và vật lý có trọng lượng:**
  * Sử dụng đường cong gia tốc/giảm tốc (`AnimationCurve`) thay vì di chuyển tuyến tính.
  * Tích hợp *Coyote Time* (cho phép nhảy trong tích tắc sau khi rời mép vực) và *Input Buffering* (ghi nhớ thao tác bấm phím sớm trước khi nhân vật đáp đất) để điều khiển nhạy và mượt.
  * Kết hợp **Cinemachine** với *Impulse Source* để tạo độ rung chấn màn hình tỷ lệ thuận với lực va chạm hoặc độ giật vũ khí.
* **Ánh sáng, Shader & Post-Processing (URP):**
  * Hạn chế sử dụng vật liệu Lit mặc định đơn điệu. Yêu cầu AI viết Custom Shader Graph (*stylized shading*, *rim light* tạo viền sáng tách nhân vật khỏi nền, hiệu ứng tan biến *dissolve* khi hạ gục mục tiêu, sương mù theo chiều sâu).
  * Tinh chỉnh *Volume Profile*: Bloom dịu, Color Grading đồng bộ bảng màu, Ambient Occlusion tạo chiều sâu góc cạnh, và Vignette động phản hồi theo lượng máu nhân vật.
* **Âm thanh đa lớp (Layered Audio):**
  * Xây dựng `AudioManager` kết nối *Audio Mixer* (tách riêng kênh Master, Music, SFX, UI).
  * Áp dụng *Object Pooling* cho các nguồn phát âm thanh (`AudioSource`) và biến thiên cao độ ngẫu nhiên (*random pitch* trong khoảng $\pm 10\%$) cho tiếng bước chân, tiếng va chạm để loại bỏ cảm giác lặp âm máy móc.
* **Thiết kế UI/UX thủ công (Tránh giao diện AI đại trà):**
  * Loại bỏ bố cục khung viền phẳng, đơn điệu thường thấy ở code AI sinh tự động.
  * Thiết kế HUD tối giản theo ngữ cảnh (tự động ẩn bớt thông số khi ngoài giao tranh), ứng dụng hiệu ứng kính mờ (*glassmorphism/blur*) có chiều sâu ánh sáng, thêm phản hồi vi mô (*micro-interactions*) khi di chuột/bấm nút và hỗ trợ đầy đủ cả chuột lẫn tay cầm (Gamepad).

---

## 5. Quy trình Sản xuất 4 Giai đoạn & "Hard Gates"

Dự án game thường rơi vào bế tắc khi liên tục thêm tính năng mới trước khi lõi game thực sự cuốn hút. Hãy thiết lập 4 cột mốc đi kèm các cổng kiểm soát (**Hard Gates**) bắt buộc:

| Giai đoạn | Mục tiêu trọng tâm | Tiêu chí qua cổng (Hard Gate) |
| :--- | :--- | :--- |
| **1. Greybox Prototype** | Chứng minh vòng lặp gameplay cốt lõi (*Core Loop*) hoạt động vui trên các khối hình học cơ bản, chưa dùng art hay UI hoàn chỉnh. | Điều khiển nhân vật phản hồi mượt; vòng lặp hành động cơ bản chạy ổn định từ $60\text{ FPS}$ trở lên; không phát sinh lỗi Console. |
| **2. Vertical Slice (Lát cắt dọc)** | Hoàn thiện 1 khu vực/màn chơi tiêu chuẩn với đầy đủ đồ họa, shader, âm thanh, UI và 1 nhánh kịch bản Ink hoàn chỉnh. | Trải nghiệm chơi thử đạt chất lượng như bản phát hành chính thức; khóa cứng kiến trúc code trước khi nhân rộng nội dung. |
| **3. Content Production** | Sản xuất hàng loạt bản đồ, vật phẩm, kẻ địch và nhiệm vụ dựa trên hệ thống `ScriptableObject` đã chuẩn hóa. | Đạt trạng thái hoàn chỉnh tính năng (*Feature Complete*); đóng băng việc thêm cơ chế gameplay mới. |
| **4. Polish & Profiling** | Dùng Unity Profiler tối ưu *Draw Calls*, kiểm soát *Garbage Collection*, cân bằng độ khó và sửa lỗi biên. | Vượt qua bài kiểm tra chơi liên tục nhiều giờ không rò rỉ bộ nhớ; xuất bản bản build sạch trên cấu hình mục tiêu. |

---

## 6. Bộ Khung Khởi Động Thực Chiến

### Mẫu file `.agents/rules/unity-pro-standards.md`
Lưu nội dung dưới đây vào thư mục `.agents/rules/` để Antigravity tự động áp dụng trong mọi phiên làm việc:

```markdown
# Unity Production Rules
1. ARCHITECTURE: Use Event-driven architecture via ScriptableObject Event Channels. Decouple UI, Audio, and Narrative (Ink) from core Gameplay logic.
2. PERFORMANCE: Avoid memory allocations in Update(). Use Object Pooling for projectiles, VFX, and audio sources. Cache all component references in Awake().
3. SAFETY: Never edit .unity or .prefab YAML files directly. Write C# Editor scripts in Assets/Editor/ to automate scene or prefab setup.
4. GAME FEEL: Every player action must trigger multi-sensory feedback (animation curve ease, particle burst, pitch-varied SFX, and subtle camera impulse).
5. WORKFLOW: Always propose an Implementation Plan before writing code. Break tasks into verifiable milestones and keep every Git commit clean and playable.
```

### Quy trình 4 bước cho mỗi phiên làm việc hàng ngày
1. **Chốt thiết kế:** Gõ lệnh `/grill-me` kèm mô tả tính năng cần làm (ví dụ: hệ thống nhặt đồ và quản lý ba lô). Trả lời các câu hỏi làm rõ của AI và duyệt file `Implementation Plan` trên khung Artifact.
2. **Thực thi theo lô nhỏ:** Yêu cầu AI triển khai từng phần qua `/swarm` hoặc từng bước rõ ràng. Sau mỗi bước, kiểm tra trực tiếp trên Unity Editor thông qua kết nối Unity MCP.
3. **Nghiệm thu thị giác (Visual Critique):** Chụp ảnh màn hình (*screenshot*) cảnh game đang chạy trong Unity, dán vào khung chat Antigravity và yêu cầu AI đóng vai *Art Director* để tự đánh giá độ tương phản ánh sáng, bố cục HUD và đề xuất tinh chỉnh shader/camera.
4. **Đóng gói phiên làm việc:** Khi tính năng chạy ổn định, yêu cầu AI cập nhật lại tiến độ vào `PROJECT_BLUEPRINT.md` và thực hiện `git commit` theo chuẩn *Conventional Commits* (`feat:`, `fix:`, `refactor:`) trước khi chuyển sang tính năng tiếp theo.

### Mẫu Prompt khởi động dự án mới (Kickoff Prompt)
```text
Vai trò: Bạn là Senior Unity Game Developer & Technical Artist. Chúng ta sẽ xây dựng game [Tên game - Thể loại].

Nguyên tắc làm việc:
1. Không viết code ngay. Hãy dùng lệnh /grill-me hỏi tôi 5 câu hỏi quan trọng nhất để chốt cơ chế gameplay cốt lõi, phong cách đồ họa và hệ thống tiến trình, sau đó xuất ra file Implementation Plan.
2. Khởi tạo bộ tài liệu nền tảng gồm GEMINI.md, PROJECT_BLUEPRINT.md và design.md trước khi tạo bất kỳ script C# nào.
3. Tuân thủ nghiêm ngặt quy tắc trong .agents/rules/unity-pro-standards.md: kiến trúc hướng sự kiện bằng ScriptableObject, tách biệt kịch bản bằng Ink, và không sửa thô file .unity/.prefab.
4. Nếu tôi đề xuất cơ chế nào gây nhàm chán, mất cân bằng hoặc ảnh hưởng hiệu năng, hãy phản biện thẳng thắn và đề xuất phương án tối ưu hơn trước khi thực hiện.
```