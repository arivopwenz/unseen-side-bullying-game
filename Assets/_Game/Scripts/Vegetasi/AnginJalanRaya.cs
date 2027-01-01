using UnityEngine;

namespace BullyingGame.Vegetasi
{
    /// <summary>
    /// Daun dan kelopak bunga yang beterbangan di sepanjang jalan raya. Partikelnya hanya hidup di
    /// sekitar kamera dan digulung sepanjang sumbu X, jadi jalan sepanjang 1 km tetap ringan dan
    /// perpindahan kamera cutscene tidak pernah memperlihatkan udara kosong.
    /// </summary>
    public sealed class AnginJalanRaya : MonoBehaviour
    {
        [SerializeField] private ParticleSystem[] sistem = null;
        [Tooltip("Batas jalan di sumbu X, lokal terhadap objek ini.")]
        [SerializeField] private Vector2 rentangX = new Vector2(-130f, 130f);
        [Tooltip("Setengah panjang jendela partikel di sekitar kamera.")]
        [SerializeField, Min(5f)] private float jangkauan = 32f;
        [Tooltip("Partikel dimatikan bila kamera lebih jauh dari ini terhadap tengah jalan.")]
        [SerializeField, Min(5f)] private float jarakAktif = 45f;
        [Tooltip("Partikel sedekat ini dengan kamera dihapus, supaya tidak masuk ke kabin mobil.")]
        [SerializeField, Min(0f)] private float jarakBersih = 4f;
        [Tooltip("Setengah lebar jalur mobil yang dibiarkan kosong saat partikel muncul.")]
        [SerializeField, Min(0f)] private float setengahJalur = 5f;
        [SerializeField, Min(1f)] private float lebarTepi = 8f;
        [SerializeField] private Vector2 tinggi = new Vector2(1f, 9f);
        [Tooltip("Jumlah partikel baru per detik untuk sistem pertama (kelopak). Sistem berikutnya (daun) mendapat sepertiganya.")]
        [SerializeField, Min(0f)] private float perDetik = 6f;

        private ParticleSystem.Particle[] penampung;
        private float[] sisa;
        private bool aktif;

        private void OnEnable()
        {
            sisa = new float[sistem.Length];
            aktif = false;
        }

        private void LateUpdate()
        {
            var kamera = UnityEngine.Camera.main;
            var dekat = kamera != null && JalanDekat(kamera.transform.position);
            if (!dekat)
            {
                if (aktif) foreach (var s in sistem) s.Clear();
                aktif = false;
                return;
            }

            var pusat = kamera.transform.position;
            for (var i = 0; i < sistem.Length; i++)
            {
                // Saat baru aktif, langsung isi udara seolah angin sudah lama bertiup.
                if (!aktif) Isi(sistem[i], pusat, Mathf.RoundToInt(Laju(i) * sistem[i].main.startLifetime.constantMax * 0.8f), true);
                sisa[i] += Laju(i) * Time.deltaTime;
                var jumlah = Mathf.FloorToInt(sisa[i]);
                sisa[i] -= jumlah;
                Isi(sistem[i], pusat, jumlah, false);
                Gulung(sistem[i], pusat);
            }
            aktif = true;
        }

        private float Laju(int i) => i == 0 ? perDetik : perDetik / 3f;

        private bool JalanDekat(Vector3 kamera)
        {
            var p = transform.InverseTransformPoint(kamera);
            return Mathf.Abs(p.z) < jarakAktif && p.x > rentangX.x - jangkauan && p.x < rentangX.y + jangkauan;
        }

        private void Isi(ParticleSystem s, Vector3 pusat, int jumlah, bool acakUmur)
        {
            for (var k = 0; k < jumlah; k++)
            {
                var sisi = Random.value < 0.5f ? -1f : 1f;
                var p = new ParticleSystem.EmitParams
                {
                    position = new Vector3(
                        pusat.x + Random.Range(-jangkauan, jangkauan),
                        transform.position.y + Random.Range(tinggi.x, tinggi.y),
                        transform.position.z + sisi * (setengahJalur + Random.value * lebarTepi)),
                    applyShapeToPosition = false,
                };
                if (acakUmur) p.startLifetime = Random.Range(0.5f, s.main.startLifetime.constantMax);
                s.Emit(p, 1);
            }
        }

        private void Gulung(ParticleSystem s, Vector3 pusat)
        {
            var maks = s.main.maxParticles;
            if (penampung == null || penampung.Length < maks) penampung = new ParticleSystem.Particle[maks];
            var n = s.GetParticles(penampung);
            var kiri = transform.position.x + rentangX.x;
            var kanan = transform.position.x + rentangX.y;
            for (var k = 0; k < n; k++)
            {
                var p = penampung[k].position;
                p.x = pusat.x - jangkauan + Mathf.Repeat(p.x - pusat.x + jangkauan, jangkauan * 2f);
                penampung[k].position = p;
                if (p.x < kiri || p.x > kanan || p.y < transform.position.y + 0.02f ||
                    (p - pusat).sqrMagnitude < jarakBersih * jarakBersih)
                    penampung[k].remainingLifetime = 0f;
            }
            s.SetParticles(penampung, n);
        }

#if UNITY_EDITOR
        public void Atur(ParticleSystem[] s, Vector2 rentang) { sistem = s; rentangX = rentang; }
#endif
    }
}
