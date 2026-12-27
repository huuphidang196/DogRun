using System.Collections.Generic;

/// <summary>
/// Luật ô ăn quan. Mười hai ô xếp vòng tròn: 0 là ô quan bên trái, 1 tới 5 là năm ô dân của Tí (từ trái sang phải),
/// 6 là ô quan bên phải, 7 tới 11 là năm ô dân của đối thủ (từ phải sang trái). Đi +1 là ngược chiều kim đồng hồ.
/// </summary>
public class MandarinBoard
{
    public const int PITS = 12;
    public const int QUAN_VALUE = 10;
    public const int START_STONES = 5;

    public readonly int[] Stones = new int[PITS];
    public readonly bool[] HasQuan = new bool[PITS];
    /// <summary>Điểm của Tí và của đối thủ.</summary>
    public readonly int[] Scores = new int[2];

    /// <summary>Một nhịp để diễn: ô nào vừa đổi, chuyện gì xảy ra.</summary>
    public struct Beat
    {
        public int Pit;
        public BeatKind Kind;
        public int Amount;
    }

    public enum BeatKind { PickUp, Drop, Capture }

    public void Reset()
    {
        for (int i = 0; i < PITS; i++)
        {
            this.HasQuan[i] = IsQuanPit(i);
            this.Stones[i] = IsQuanPit(i) ? 0 : START_STONES;
        }

        this.Scores[0] = this.Scores[1] = 0;
    }

    public void CopyFrom(MandarinBoard other)
    {
        for (int i = 0; i < PITS; i++)
        {
            this.Stones[i] = other.Stones[i];
            this.HasQuan[i] = other.HasQuan[i];
        }

        this.Scores[0] = other.Scores[0];
        this.Scores[1] = other.Scores[1];
    }

    public static bool IsQuanPit(int pit) => pit == 0 || pit == 6;
    public static int Next(int pit, int direction) => (pit + direction + PITS) % PITS;
    public static int FirstPit(int side) => side == 0 ? 1 : 7;

    public int GetValue(int pit) => this.Stones[pit] + (this.HasQuan[pit] ? QUAN_VALUE : 0);

    /// <summary>Hết quan tàn dân: cả hai ô quan đều trống thì ván cờ kết thúc.</summary>
    public bool IsOver => this.GetValue(0) == 0 && this.GetValue(6) == 0;

    public bool IsSideEmpty(int side)
    {
        for (int i = 0; i < 5; i++) if (this.Stones[FirstPit(side) + i] > 0) return false;
        return true;
    }

    /// <summary>Năm ô nhà mình trống trơn tới lượt: lấy năm quân đã ăn được rải lại mỗi ô một quân.</summary>
    public void Refill(int side)
    {
        for (int i = 0; i < 5; i++) this.Stones[FirstPit(side) + i] = 1;
        this.Scores[side] -= 5;
    }

    /// <summary>Rải quân từ một ô. Trả về số điểm ăn được, ghi từng nhịp vào beats nếu có.</summary>
    public int Sow(int side, int pit, int direction, List<Beat> beats = null)
    {
        int gained = 0;
        int position = pit;
        int hand = this.PickUp(pit, beats);

        // Ván nào cũng dừng sau hữu hạn nhịp, đếm chặn trên cho chắc
        for (int guard = 0; guard < 400; guard++)
        {
            while (hand > 0)
            {
                position = Next(position, direction);
                this.Stones[position]++;
                hand--;
                beats?.Add(new Beat { Pit = position, Kind = BeatKind.Drop, Amount = 1 });
            }

            int next = Next(position, direction);

            // Ô kế là ô quan còn quân: mất lượt
            if (IsQuanPit(next) && this.GetValue(next) > 0) break;

            // Ô kế còn dân: bốc lên rải tiếp
            if (this.GetValue(next) > 0)
            {
                hand = this.PickUp(next, beats);
                position = next;
                continue;
            }

            // Ô kế trống: ăn ô sau nó, cứ trống rồi có quân xen kẽ thì ăn liền
            while (this.GetValue(next) == 0)
            {
                int after = Next(next, direction);
                int value = this.GetValue(after);
                if (value == 0) break;

                gained += value;
                this.Stones[after] = 0;
                this.HasQuan[after] = false;
                beats?.Add(new Beat { Pit = after, Kind = BeatKind.Capture, Amount = value });
                next = Next(after, direction);
            }

            break;
        }

        this.Scores[side] += gained;
        return gained;
    }

    private int PickUp(int pit, List<Beat> beats)
    {
        int hand = this.Stones[pit];
        this.Stones[pit] = 0;
        beats?.Add(new Beat { Pit = pit, Kind = BeatKind.PickUp, Amount = hand });
        return hand;
    }

    /// <summary>Ván đã xong: dân còn lại bên nào thì về bên đó.</summary>
    public void CollectRest()
    {
        for (int side = 0; side < 2; side++)
        {
            for (int i = 0; i < 5; i++)
            {
                this.Scores[side] += this.Stones[FirstPit(side) + i];
                this.Stones[FirstPit(side) + i] = 0;
            }
        }
    }

    /// <summary>Máy chọn nước: ăn được nhiều mà ít để đối thủ ăn lại. noise càng lớn thì máy càng hay đi nhầm.</summary>
    public bool TryChoose(int side, float noise, System.Random random, out int bestPit, out int bestDirection)
    {
        bestPit = -1;
        bestDirection = 1;
        float best = float.MinValue;
        MandarinBoard trial = new MandarinBoard();
        MandarinBoard reply = new MandarinBoard();

        for (int i = 0; i < 5; i++)
        {
            int pit = FirstPit(side) + i;
            if (this.Stones[pit] == 0) continue;

            for (int direction = -1; direction <= 1; direction += 2)
            {
                trial.CopyFrom(this);
                float value = trial.Sow(side, pit, direction);

                int danger = 0;
                for (int k = 0; k < 5; k++)
                {
                    int other = FirstPit(1 - side) + k;
                    if (trial.Stones[other] == 0) continue;

                    for (int turn = -1; turn <= 1; turn += 2)
                    {
                        reply.CopyFrom(trial);
                        danger = System.Math.Max(danger, reply.Sow(1 - side, other, turn));
                    }
                }

                value += -danger * .7f + (float)random.NextDouble() * noise;
                if (value <= best) continue;

                best = value;
                bestPit = pit;
                bestDirection = direction;
            }
        }

        return bestPit >= 0;
    }
}
