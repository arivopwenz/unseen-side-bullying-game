"""Membuat ulang 05_Naskah_Dialog_Lengkap.md dari aset dan kode game (hanya membaca, tidak mengubah game).
Jalankan dari folder utama proyek:  python document/Serah_Terima_Claude/alat/buat_naskah.py"""
import re, glob, os

SKRIP = 'Assets/_Game/Scripts/'
LV = 'Assets/_Game/Scenes/Levels/'
HASIL = 'document/Serah_Terima_Claude/05_Naskah_Dialog_Lengkap.md'


def baca(p):
    return open(p, encoding='utf-8-sig', errors='ignore').read()


def lepas(s):
    """Nilai string YAML Unity menjadi teks biasa (termasuk yang terlipat ke beberapa baris)."""
    s = re.sub(r'[ \t]*\n(?:[ \t]*\n)+[ \t]*', '\x00', s.strip())
    s = re.sub(r'\\?[ \t]*\n[ \t]*\\?', lambda m: '' if m[0].startswith('\\') and '\\' in m[0][1:] else ' ', s)
    s = s.replace('\x00', ' ')
    if s.startswith('"'):
        s = s[1:-1]
        s = re.sub(r'\\x([0-9A-Fa-f]{2})|\\u([0-9A-Fa-f]{4})', lambda m: chr(int(m[1] or m[2], 16)), s)
        s = s.replace('\\"', '"').replace('\\n', ' / ').replace('\\ ', ' ')
    elif s.startswith("'"):
        s = s[1:-1].replace("''", "'")
    return re.sub(r' {2,}', ' ', s).strip()


def sel(s):
    return s.replace('|', '\\|')


def nilai(blok, nama):
    m = re.search(r'^  ' + nama + r': (.*(?:\n(?:    .*|[ \t]*$))*)', blok, re.M)
    return lepas(m[1]) if m else ''


def timeline(judul, path):
    teks = baca(LV + path)
    blok = {m[1]: m[2] for m in re.finditer(r'^--- !u!\d+ &(-?\d+)[^\n]*\n(.*?)(?=^--- |\Z)', teks, re.M | re.S)}
    isi, akhir = [], 0
    for b in blok.values():
        if 'm_Clips:' not in b:
            continue
        for c in re.finditer(r'm_Start: ([-\d.e]+)(.*?)m_Asset: \{fileID: (-?\d+).*?m_Duration: ([-\d.e]+)', b, re.S):
            mulai, lama = float(c[1]), float(c[4])
            akhir = max(akhir, mulai + lama)
            a = blok.get(c[3])
            if a and re.search(r'^  dialogue:', a, re.M):
                isi.append((mulai, lama, nilai(a, 'speaker'), nilai(a, 'dialogue')))
    out = [f'### Cutscene: {judul}', '', f'Berkas `{path}` · {len(isi)} dialog · panjang {akhir:.1f} detik', '',
           '| Detik | Lama | Pembicara | Dialog |', '|---:|---:|---|---|']
    out += [f'| {m:.1f} | {l:.1f} | {s.title() if s.isupper() else s} | {sel(d)} |' for m, l, s, d in sorted(isi)]
    return out + [''], len(isi)


TOKOH = {'Aji', 'Bima', 'Radit', 'Raka', 'Memet', 'Fatimah', 'Sikka', 'Bu Ratna', 'Pak Damar', 'Ayah', 'Ibu',
         'Ibu Kantin', 'Vivi', 'Sahrul', 'Nando', 'Laura'}
LEWAT = re.compile(r'Debug\.|new GameObject|Header\(|Tooltip\(|Resources\.Load|CrossFade|StringToHash|\.name ==|MenuItem|'
                   r'StoryOverlay\.Rect|Shader|Range\(|LogError|\.Find\(|GetState|HasState|throw |CreateLibraryTarget|const string (?:Scene|Ending)')
BUKAN = re.compile(r'Idle|Dodge|Cross (?:Left|Right)|Push Contest|Swing|Step Back|Reaction|Punch|walks|runs into|walking|sitting|'
                   r'classmates|^CM\b|^Level0\d|^\W*$|^Gamepad|^Timeline |^Cutscene |^Memet - |^Aji - |^bed |^Slot |^Latar |'
                   r'^Bayangan|^Nomor |^Judul |^Chapter (?:Title|Summary)$|^Tempat mengambil|^Balas Fatimah$|^Bu Ratna$|^Pak Damar$')
LITERAL = re.compile(r'\$?@?"((?:[^"\\]|\\.)*)"')
# Baris chat dan pertanyaan yang nama pembicaranya tidak tertulis di string.
SIAPA = {
    ('Events/Level03AjiAftermath.cs', 110): 'Fatimah (chat)', ('Campaign/EpilogueScene.cs', 17): 'Teks penutup',
    ('Events/Level03AjiPhoneFlow.cs', 169): 'Aji (batin)', ('Events/Level03AjiPhoneFlow.cs', 170): 'Aji (batin)',
    ('Events/Level03AjiPhoneFlow.cs', 171): 'Aji (batin)', ('Events/Level03AjiPhoneFlow.cs', 193): 'Memet (chat)',
    ('Events/Level03AjiPhoneFlow.cs', 199): 'Memet (chat)', ('Events/Level03AjiPhoneFlow.cs', 200): 'Bima (chat)',
    ('Events/Level03AjiPhoneFlow.cs', 205): 'Radit (chat)', ('Events/Level03AjiAftermath.cs', 72): 'Aji (draf, dihapus)',
    ('Events/Level03AjiAftermath.cs', 105): 'Fatimah (chat)', ('Events/Level03AjiAftermath.cs', 106): 'Fatimah (chat)',
    ('Events/Level03AjiAftermath.cs', 109): 'Fatimah (chat)', ('Events/Level03AjiAftermath.cs', 201): 'Raka (chat)',
    ('Events/Level03AjiAftermath.cs', 218): 'Sikka sebagai “Anonim” (chat)',
    ('Events/Level03AjiAftermath.cs', 219): 'Sikka sebagai “Anonim” (chat)',
    ('Events/Level03PhoneFlow.cs', 275): 'Memet (batin)', ('Events/Level03PhoneFlow.cs', 276): 'Memet (batin)',
    ('Events/Level03PhoneFlow.cs', 277): 'Memet (batin)', ('Events/Level03PhoneFlow.cs', 319): 'Memet (chat)',
    ('Events/ClassroomDuel.cs', 929): 'Raka', ('Events/Level03PhoneFlow.cs', 323): 'Memet (draf, dihapus)', ('Events/MemetHomePrototype.cs', 393): 'Memet (batin)',
    ('Events/Level04BKDirector.cs', 69): 'Aji', ('Events/Level04BKDirector.cs', 70): 'Aji',
    ('Events/Level04BKDirector.cs', 71): 'Aji', ('Events/ClassroomDuel.cs', 817): 'Aji (pilihan)',
}
for n in (276, 282, 289, 295, 301):
    SIAPA['Events/LevelOneDayTwoFlow.Library.cs', n] = 'Memet (curiga)'
for n in (277, 283, 290, 296, 302):
    SIAPA['Events/LevelOneDayTwoFlow.Library.cs', n] = 'Aji (pilihan)'
for n in (207, 208, 209, 211):
    SIAPA['Events/LevelOneDayTwoFlow.cs', n] = 'Bima'
for n in (349, 350, 351):
    SIAPA['Events/LevelOneDayTwoFlow.cs', n] = 'Memet (teriak)'
for n in (1176, 1177):
    SIAPA['Events/LevelOneDayTwoFlow.cs', n] = 'Aji (pilihan)'
for n in range(140, 144):
    SIAPA['Events/LevelOneDayTwoFlow.Library.cs', n] = 'Aji (batin)'
for n in (118, 119, 120):
    SIAPA['UI/Level04PhoneQuest.cs', n] = 'Memet (pilihan)'
for n in (123, 124, 125):
    SIAPA['UI/Level04PhoneQuest.cs', n] = 'Aji (pilihan)'
SIAPA['UI/Level04PhoneQuest.cs', 82] = 'Aji (batin)'
SIAPA['UI/Level04PhoneQuest.cs', 168] = 'Memet (batin)'
SIAPA['Events/Level03PartTwoDirector.cs', 419] = 'Teman yang diajak'
SIAPA['Events/LevelOneDayTwoFlow.cs', 1791] = 'Bima'
# Nama tokoh di sini hanya label, bukan orang yang berbicara.
LABEL = {('Events/Level03PhoneFlow.cs', 68), ('Events/Level03PhoneFlow.cs', 69), ('UI/Level04PhoneQuest.cs', 38), ('UI/Level04PhoneQuest.cs', 39)}


def kode(judul, *berkas, mulai=1, akhir=99999):
    out, jumlah = [f'### Dari kode: {judul}', ''], 0
    for f in berkas:
        baris = []
        for n, l in enumerate(baca(SKRIP + f).splitlines(), 1):
            if not mulai <= n <= akhir or l.strip().startswith('//') or LEWAT.search(l):
                continue
            ls = [m[1].replace('\\"', '"').replace('\\u2022', '•').replace('\\n', ' / ').strip() for m in LITERAL.finditer(l)]
            ls = [s for s in ls if not s.startswith(('Level0', '<color=#95EDDA>Memet</color>\n'))]
            i = 0
            while i < len(ls):
                s = ls[i]
                if s in TOKOH and (f, n) not in LABEL and i + 1 < len(ls) and ' ' in ls[i + 1]:
                    baris.append((n, s, ls[i + 1]))
                    i += 2
                    continue
                m = re.match(r'^([A-Z][A-Za-z ]{1,16}): (.+)$', s) or re.match(r'^([A-Z][A-Za-z ]{1,10}) / (.+)$', s)
                if m and m[1] in TOKOH and (f, n) not in LABEL:
                    baris.append((n, m[1], m[2]))
                elif len(s.split()) >= 2 and re.search('[a-z]{2}', s) and not BUKAN.search(s) and s not in TOKOH:
                    baris.append((n, SIAPA.get((f, n), '_layar_'), s))
                elif (f, n) in SIAPA and len(s) > 3 and s.endswith(('.', '!', '?', '…')):
                    baris.append((n, SIAPA[f, n], s))
                i += 1
        jumlah += sum(b[1] != '_layar_' for b in baris)
        out += [f'`Scripts/{f}`', '', '| Baris | Pembicara | Teks |', '|---:|---|---|']
        out += [f'| {n} | {p} | {sel(t)} |' for n, p, t in baris] + ['']
    return out, jumlah


def aktor(judul, scene):
    out = [f'### Dari scene: {judul}', '', f'Tersimpan di komponen scene `{scene}` (ubah lewat Inspector).', '',
           '| Pembicara | Dialog |', '|---|---|']
    n = 0
    for b in re.findall(r'^  lines:\n((?:  - speaker: .*\n(?:    .*\n|[ \t]*\n)*)+)', baca(LV + scene), re.M):
        for m in re.finditer(r'  - speaker: (.*)\n    text: (.*(?:\n(?:      .*|[ \t]*$))*)', b):
            out.append(f'| {lepas(m[1])} | {sel(lepas(m[2]))} |')
            n += 1
        out.append('| | |')
    return out + [''], n


def kartu(judul, path):
    t = baca('Assets/_Game/' + path)
    frasa = {m[1]: lepas(m[2]) for m in re.finditer(r'  - id: (\S+)\n    text: (.*(?:\n      .*)*)', t)}
    waktu, coba = re.search(r'timeLimitSeconds: (\S+)', t)[1], re.search(r'maxAttempts: (\S+)', t)[1]
    out = [f'### Kartu kata: {judul}', '', f'`Assets/_Game/{path}` · {waktu} detik · {coba} kesempatan', '',
           f'- Judul: {nilai(t, "title")}', f'- Konteks: {nilai(t, "context")}', f'- Petunjuk: {nilai(t, "hint")}',
           f'- Umpan balik: {nilai(t, "feedback")}',
           '- Kalimat jadi: **' + ' '.join(frasa[k] for k in re.findall(r'  - correctId: (\S+)', t)) + '**',
           f'- Kolom `response`: {nilai(t, "response") or "(kosong)"}', '',
           '| Kotak | Benar | Pengecoh |', '|---|---|---|']
    for g in re.finditer(r'  - correctId: (\S+)\n    label: (.*)\n    optionIds:\n((?:    - .*\n?)+)', t):
        opsi = re.findall(r'- (\S+)', g[3])
        out.append(f'| {sel(lepas(g[2]))} | {sel(frasa[g[1]])} | ' + ' / '.join(sel(frasa[o]) for o in opsi if o != g[1]) + ' |')
    return out + [''], 0


def chat_awal():
    t = baca(LV + 'Level_03/level03_Hp_Aji.unity')
    out = ['### Dari scene: chat pertama di grup', '', '`Level_03/level03_Hp_Aji.unity`, teks di objek pesan.', '', '| Pembicara | Teks |', '|---|---|']
    for siapa, awal in (('Bima (chat)', 'Met, hapus fotoku'), ('Radit (chat)', 'Met, kami nggak pernah')):
        m = re.search(r'm_text: (' + awal + r'.*(?:\n    .*)*)', t)
        out.append(f'| {siapa} | {lepas(m[1])} |')
    return out + [''], 2


def hari_kedua():
    t = baca('Assets/_Game/Data/LevelOnePRD/Level01_HariKedua.asset')
    out, n = ['### Dari aset: langkah misi Level 1', '', '`Assets/_Game/Data/LevelOnePRD/Level01_HariKedua.asset`', '',
              '| Langkah | Pembicara | Dialog |', '|---|---|---|'], 0
    for b in re.split(r'^  - id: ', t, flags=re.M)[1:]:
        for m in re.finditer(r'^    - (.*(?:\n      .*)*)', b.split('puzzle:')[0], re.M):
            p, _, d = lepas(m[1]).partition(': ')
            out.append(f'| {b.split()[0]} | {p} | {sel(d)} |')
            n += 1
    return out + [''], n


P, C1, C2, C3, C4 = 'Prologue/cutscene/', 'Level_01/cutscene/', 'Level_02/Cutscene/', 'Level_03/Cutscene/', 'Level_04/cutscene/'
MASUK = P + 'Scene Masuk kelas/'
SUSUNAN = [
    ('Prolog', [
        timeline('Prologue (di mobil)', P + 'Scene Prologue/Prologue.playable'),
        timeline('Prologue Keluar Mobil', P + 'Scene Prologue/Prologue Turun mobil.playable'),
        aktor('Tutorial, bicara dengan Bima', 'Prologue/Tutorial.unity'),
        kode('Tutorial', 'UI/TutorialBimaDialogueScenario.cs'),
        timeline('Masuk Kelas', MASUK + 'MasukKelas.playable'),
        aktor('Perkenalan, tujuh teman kelas', 'Prologue/Perkenalan.unity'),
        kode('Perkenalan (objektif)', 'Prologue/PrologueFlow.cs'),
        timeline('Tanya Sikka', MASUK + 'TanyaSikka.playable'),
        timeline('Istirahat', MASUK + 'Istirahat.playable'),
        timeline('Pulang Bersama', MASUK + 'Pulang Bersama.playable')]),
    ('Level 1', [
        timeline('Istirahat hari kedua', C1 + 'Istirahat.playable'), hari_kedua(),
        timeline('Kantin, bekal direbut', C1 + 'Scene Canteen/Canteen.playable'),
        kode('Alur Level 1', 'Core/LevelOne/LevelOneDirector.cs'),
        kode('Kejar-kejaran, zona aman, panduan Bima', 'Events/LevelOneDayTwoFlow.cs', mulai=203, akhir=360),
        kode('Pertemuan dan pengejaran', 'Events/LevelOneDayTwoFlow.cs', mulai=1600, akhir=1999),
        kartu('Level 1', 'Data/LevelOnePRD/WRD_L01_01.asset'),
        timeline('Botol dan bekal dikembalikan', C1 + 'Scene Botol bima/Cutscene BotolTimeline.playable')]),
    ('Level 2', [
        timeline('Bu Ratna memberi tugas', C2 + 'Intro Bu Guru beri tugas.playable'),
        timeline('Perpustakaan', C2 + 'Perpustakaan Membaca.playable'),
        kode('Mencari kacamata dan kecurigaan Memet', 'Events/LevelOneDayTwoFlow.Library.cs'),
        kode('Pilih Respons, mengembalikan kacamata', 'Events/LevelOneDayTwoFlow.cs', mulai=770, akhir=1470),
        kode('Selingan menulis rangkuman', 'Events/LibrarySeating.cs'),
        timeline('Aji vs Memet', C2 + 'Aji vs Memet.playable'),
        kode('Duel kelas dan laporan', 'Events/ClassroomDuel.cs')]),
    ('Level 3', [
        timeline('Pulang sekolah', C3 + 'Memet Pulang ke Rumah.playable'),
        kode('Rumah Memet', 'Events/MemetHomeOpening.cs', 'Events/MemetHomePrototype.cs', 'Events/MemetFatherPhone.cs'),
        kode('HP Memet', 'Events/Level03PhoneFlow.cs'),
        kartu('Unggahan Bima', 'Data/Level03PhoneCaption.asset'), kartu('Unggahan Radit', 'Data/Level03PhoneCaptionRadit.asset'),
        kartu('Unggahan Aji', 'Data/Level03PhoneCaptionAji.asset'),
        chat_awal(),
        kode('HP Aji', 'Events/Level03AjiPhoneFlow.cs', 'Events/Level03AjiAftermath.cs'),
        kartu('Balasan untuk Fatimah', 'Data/Level03AjiThankYou.asset'),
        timeline('Raka bercerita', C3 + 'Level03_02_RakaBercerita.playable'),
        kode('Bagian 2, mengumpulkan teman', 'Events/Level03PartTwoDirector.cs', 'Events/Level03BottleSearch.cs'),
        kartu('Mengajak Bima', 'Data/Level03Bagian02_Bima.asset'), kartu('Mengajak Radit', 'Data/Level03Bagian02_Radit.asset'),
        kartu('Mengajak Fatimah', 'Data/Level03Bagian02_Fatimah.asset')]),
    ('Level 4', [
        timeline('Berani Bercerita (koridor)', C4 + 'Pembukaan/Berani Bercerita.playable'),
        kode('Tiga quest HP: Siapkan bukti, Sampaikan laporan, Tarik kiriman', 'UI/Level04PhoneQuest.cs'),
        timeline('Masuk Bersama', C4 + 'Pembukaan/Masuk Bersama.playable'),
        timeline('Sapaan Bu Ratna', C4 + 'Pembukaan/Sapaan Bu Ratna.playable'),
        kode('Kantor guru dan ajakan Raka', 'Events/Level04SchoolDirector.cs'),
        kode('Berjalan ke ruang BK', 'Events/Level04CorridorWalk.cs'),
        timeline('Ruang BK', C4 + 'Ruang BK.playable'),
        kode('Tanya jawab dan ledakan emosi Memet', 'Events/Level04BKDirector.cs'),
        kode('Tangkis ejekan dan dorong ejekan', 'Events/Level04ShadowFight.cs'),
        kartu('BK putaran 1', 'Scenes/Levels/Level_04/RuangBK/BK_Sanggahan_1.asset'),
        kartu('BK putaran 2', 'Scenes/Levels/Level_04/RuangBK/BK_Sanggahan_2.asset'),
        kartu('BK putaran 3', 'Scenes/Levels/Level_04/RuangBK/BK_Sanggahan_3.asset'),
        timeline('Satu Bangku (penutup Level 4)', C4 + 'Ingatan/Ruang BK - Satu Bangku.playable')]),
    ('Epilog', [
        timeline('Epilog', 'Epilog/Epilog.playable'), kode('Kalimat penutup', 'Campaign/EpilogueScene.cs')]),
    ('Dipakai bersama', [
        kode('Layar gagal', 'UI/GameOverUIController.cs'), kode('Ringkasan akhir chapter', 'UI/ChapterOneSummary.cs'),
        kode('Papan kartu kata', 'UI/QuestKataUIController.cs')]),
]

if __name__ == '__main__':
    out = ['# 05 · Naskah dialog lengkap', '',
           'Dokumen ini dibuat otomatis oleh [alat/buat_naskah.py](alat/buat_naskah.py) dari aset dan kode. Jangan sunting di sini: '
           'ubah di sumbernya, lalu jalankan ulang skripnya.', '',
           '- **Cutscene**: teks ada di klip Timeline. Mengubah teks berarti rekaman suaranya ikut tidak cocok.',
           '- **Dari kode**: nomor baris menunjuk ke berkas C#. `_layar_` = teks antarmuka atau objektif, bukan ucapan. '
           '`{…}` diisi saat game berjalan, ` / ` = baris baru.',
           '- **Kartu kata**: urutan pilihan diacak saat bermain.', '', 'RINGKAS', '']
    ringkas = ['| Bagian | Baris ucapan |', '|---|---:|']
    for judul, bagian in SUSUNAN:
        out += [f'## {judul}', '']
        n = 0
        for isi, jumlah in bagian:
            out += isi
            n += jumlah
        ringkas.append(f'| {judul} | {n} |')
    i = out.index('RINGKAS')
    out[i:i + 1] = ringkas
    open(HASIL, 'w', encoding='utf-8', newline='\n').write('\n'.join(out).rstrip() + '\n')
    print('\n'.join(ringkas), '\n', HASIL, len(out), 'baris')
