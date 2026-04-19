# Chess 3D (Unity)

Du an co vua 3D xay dung bang Unity, ho tro:
- Human vs Human
- Human vs AI
- AI vs AI

He thong AI dang dung mo hinh hybrid:
- Opening Book
- Endgame Tablebase
- Online Stockfish (2 endpoint + failover)
- Minimax fallback

## 1. Tong quan

Du an tap trung vao:
- Trai nghiem co vua 3D
- AI co the scale theo Elo
- Co bo cong cu test/benchmark Elo qua gauntlet
- Co fallback khi API online loi/rate-limit

## 2. Cau truc chinh

Mot so script quan trong:
- `Assets/_Scripts/GameManager.cs`: Dieu phoi gameplay, AI turn, endpoint failover runtime
- `Assets/_Scripts/Core/GameState.cs`: Trang thai van co, luat move, cap nhat castling rights
- `Assets/_Scripts/Core/RulesEngine.cs`: Luat hop le, check/checkmate/stalemate, castling logic
- `Assets/_Scripts/AI/OnlineStockfishService.cs`: Goi endpoint online Stockfish + parse move
- `Assets/_Scripts/AI/AIGauntlet.cs`: Benchmark hybrid AI vs legacy AI, uoc luong Elo
- `Assets/_Scripts/Board.cs`: Setup va render ban co/piece tren scene 3D

## 3. Cai dat va mo project

Yeu cau:
- Unity version tuong thich voi project (mo `ProjectSettings/ProjectVersion.txt` de xem chinh xac)

Cach mo:
1. Open Unity Hub
2. Add/Open folder project
3. Mo scene trong `Assets/Scenes`
4. Play trong Editor

## 4. Cach choi co ban

- Click vao quan de chon
- Cac nuoc hop le duoc highlight
- Click o dich de di chuyen
- He thong tu kiem tra nuoc hop le theo RulesEngine

## 5. AI va Elo

GameManager co slider/range Elo (`600 - 3000`) de scale muc do AI.

Khi Elo thay doi, he thong se map qua:
- Stockfish depth
- movetime (ms)
- timeout (ms)

Luu y quan trong voi endpoint `stockfish.online`:
- Depth bi gioi han `< 16`
- Service da tu clamp de tranh loi API

## 6. Online Stockfish failover (2 endpoint)

Project ho tro 2 endpoint:
- Primary endpoint
- Backup endpoint

Co che:
1. Thu endpoint uu tien truoc
2. Neu loi, thu endpoint con lai
3. Endpoint loi se bi danh dau unhealthy tam thoi (cooldown)
4. Chi fallback sang endpoint con song

Log se cho biet ro:
- Endpoint nao loi
- Ly do loi
- `retryAfterMs`
- Trang thai endpoint bi skip khi dang unhealthy

## 7. AIGauntlet (benchmark Elo)

`AIGauntlet` dung de do suc manh Hybrid AI so voi Legacy AI:
- So tran
- W/L/D
- Hybrid score
- Elo delta
- estimatedHybridElo
- ti le Stockfish success/failure theo nhom loi

Ban co the chay qua Inspector:
- Run AI Gauntlet
- Run Elo Calibration Sweep

## 8. Castling voi setup 3D tuy bien

Project da ho tro castling theo setup vua hien tai tren back rank,
khong bat buoc vua phai nam o file e nhu setup 2D co dien.

Dieu nay giup giu dung setup 3D ban dang dung ma van nhap thanh hop le.

## 9. Troubleshooting nhanh

### 9.1 404 `Cannot GET /v1`
Endpoint dang bi goi sai method/path. Kiem tra endpoint va request style.

### 9.2 `Missing parameter`
API can tham so khac voi request hien tai. Kiem tra format fen/depth/movetime.

### 9.3 429 / Access denied
Bi rate-limit/WAF. Giam tan suat goi, doi cooldown, hoac dung local Stockfish.

### 9.4 Depth must be less than 16
Rang buoc cua `stockfish.online`. Service da tu xu ly clamp.

## 10. Huong mo rong

- Chuyen sang local Stockfish (UCI) de tranh quota/rate-limit
- Tang bo test gauntlet 100-200 game de Elo on dinh hon
- Fine-tune mapping Elo -> depth/movetime theo calibration sweep

## License

MIT License. Xem chi tiet tai file LICENSE.
