namespace BunDauPeo.UI
{
    // Hiệu ứng làm con của một FxSpot: điểm hiệu ứng bật thì Play, tắt thì Stop. Loại hiệu ứng mới cài giao diện này, không sửa FxSpot (D-023 mục 8.2).
    public interface IFxPlayable
    {
        void Play();
        void Stop();
    }
}
