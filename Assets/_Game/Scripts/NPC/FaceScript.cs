using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static BullyingGame.NPC.FaceMood;

namespace BullyingGame.NPC
{
    /// <summary>
    /// Naskah ekspresi: siapa berwajah apa, per detik cutscene atau per baris dialog, termasuk tokoh yang sedang mendengarkan.
    /// Untuk mengubah akting sebuah adegan cukup ubah tabel di sini; Timeline dan animasi badan tidak perlu disentuh.
    /// </summary>
    internal static class FaceScript
    {
        private const float HoldAfterLine = 4f;

        // Dialog gameplay di bawah hanya untuk Level 1. Cutscene bisa dimuat secara aditif.
        private static bool InLevelOne => SceneManager.GetSceneByName(Core.ChapterSceneFlow.LevelOneSceneName).isLoaded;

        // Nama aset Timeline -> tokoh -> (detik mulai, ekspresi). Ekspresi bertahan sampai entri berikutnya.
        private static readonly Dictionary<string, Dictionary<string, (float at, FaceMood mood)[]>> Beats = new()
        {
            ["Prologue"] = new()
            {
                ["Ayah"] = new[] { (0f, Netral), (6.4f, Khawatir), (10.7f, Senyum), (28.9f, Tegas), (41.6f, Senyum), (46.3f, Senang), (47.4f, Senyum) },
                ["Aji"] = new[] { (0f, Khawatir), (6.4f, Sedih), (12f, Netral), (17f, Khawatir), (23f, Senyum), (29f, Netral), (41.6f, Senyum), (46.8f, Lega) }
            },
            ["Prologue Turun mobil"] = new()
            {
                ["Ayah"] = new[] { (0f, Senyum), (7.2f, Tegas), (9.7f, Senyum) },
                ["Aji"] = new[] { (0f, Netral), (7.2f, Khawatir), (12.5f, Senyum), (22f, Netral), (28.8f, Kaget), (29.5f, Senyum), (38.3f, Netral), (42.3f, Lega) },
                ["Bima"] = new[] { (28.5f, Netral), (31f, Senyum), (42.2f, Senang), (43.2f, Senyum) }
            },
            ["MasukKelas"] = new()
            {
                ["Bu Ratna"] = new[] { (0f, Senyum), (21.2f, Netral) },
                ["Aji"] = new[] { (0f, Khawatir), (9.2f, Senyum), (17f, Lega), (21.6f, Netral) },
                ["Memet"] = new[] { (10.6f, Netral), (20.7f, Mengejek) },
                ["Raka"] = new[] { (10.6f, Senyum), (21.4f, Mengejek) },
                ["Bima"] = new[] { (9f, Senyum), (21.6f, Khawatir) }
            },
            ["TanyaSikka"] = new()
            {
                ["Aji"] = new[] { (0f, Netral), (6f, Khawatir) },
                ["Bima"] = new[] { (0f, Netral), (4f, Khawatir), (11.1f, Sedih) }
            },
            ["Istirahat Prolog"] = new()
            {
                ["Bu Ratna"] = new[] { (0f, Senyum), (4f, Tegas), (7f, Netral) },
                ["Aji"] = new[] { (0f, Netral), (28.4f, Kaget), (30f, Khawatir), (42f, Kecewa), (47f, Khawatir), (52.2f, Senyum) },
                ["Bima"] = new[] { (0f, Senyum), (16f, Khawatir), (24.4f, Marah), (28.5f, Kaget), (29.6f, Takut), (41.9f, Sedih), (54f, Netral), (56.6f, Lega) },
                ["Radit"] = new[] { (0f, Netral), (16f, Khawatir), (19.6f, Takut), (29.6f, Kaget), (30.5f, Khawatir) },
                ["Memet"] = new[] { (11.6f, Mengejek), (24.8f, Marah), (30.2f, Mengejek) },
                ["Raka"] = new[] { (12f, Mengejek), (19.6f, Marah), (22.3f, Mengejek), (29f, Kaget), (30f, Khawatir) }
            },
            ["Pulang Bersama"] = new()
            {
                ["Radit"] = new[] { (0f, Kecewa), (8f, Khawatir), (13f, Takut), (19f, Sedih), (33.9f, Lega) },
                ["Bima"] = new[] { (0f, Sedih), (8f, Takut), (13f, Khawatir), (21.4f, Sedih), (34.5f, Lega), (37f, Senyum) },
                ["Aji"] = new[] { (0f, Khawatir), (18.7f, Kaget), (19.6f, Khawatir), (32.8f, Senyum) }
            },
            // Bel istirahat: kelas bubar, Memet dan Raka keluar, Radit menyendiri, Aji melihat Bima.
            ["Istirahat"] = new()
            {
                ["Aji"] = new[] { (0f, FaceMood.Senang), (4.1f, FaceMood.Netral), (10.7f, FaceMood.Senyum), (29.2f, FaceMood.Kaget), (30.4f, FaceMood.Khawatir), (31.6f, FaceMood.Senyum) },
                ["Bu Ratna"] = new[] { (0f, FaceMood.Netral), (4f, FaceMood.Senyum), (7.1f, FaceMood.Senang), (8.6f, FaceMood.Tegas), (10.7f, FaceMood.Senyum) },
                ["Vivi"] = new[] { (0f, FaceMood.Netral), (10.5f, FaceMood.Senang), (12.8f, FaceMood.Senyum) },
                ["Memet"] = new[] { (0f, FaceMood.Netral), (14.4f, FaceMood.Mengejek) },
                ["Raka"] = new[] { (0f, FaceMood.Netral), (14.4f, FaceMood.Senyum), (17.5f, FaceMood.Senang), (20.7f, FaceMood.Mengejek) },
                ["Radit"] = new[] { (0f, FaceMood.Sedih) },
                ["Bima"] = new[] { (0f, FaceMood.Netral), (7.2f, FaceMood.Senyum), (17.6f, FaceMood.Khawatir) }
            },
            // Bekal dirampas di dekat kantin.
            ["Canteen"] = new()
            {
                ["Bima"] = new[] { (0f, FaceMood.Senyum), (5f, FaceMood.Senang), (8.3f, FaceMood.Senyum), (12f, FaceMood.Senang), (15.2f, FaceMood.Kaget), (16.6f, FaceMood.Khawatir), (21.3f, FaceMood.Takut), (27.3f, FaceMood.Kaget), (27.95f, FaceMood.Panik), (31.2f, FaceMood.Sedih) },
                ["Aji"] = new[] { (0f, FaceMood.Senyum), (8.5f, FaceMood.Senang), (11.9f, FaceMood.Senyum), (15.4f, FaceMood.Kaget), (16.8f, FaceMood.Khawatir), (27.4f, FaceMood.Kaget), (28.8f, FaceMood.Marah) },
                ["Memet"] = new[] { (0f, FaceMood.Mengejek), (24.6f, FaceMood.Marah), (27.3f, FaceMood.Mengejek), (28.6f, FaceMood.Senang), (31.2f, FaceMood.Mengejek), (32.7f, FaceMood.Senang), (34.2f, FaceMood.Mengejek) },
                ["Raka"] = new[] { (0f, FaceMood.Mengejek), (18.4f, FaceMood.Senang), (21.2f, FaceMood.Mengejek), (28.3f, FaceMood.Senang), (30f, FaceMood.Mengejek), (32.8f, FaceMood.Senang), (34.7f, FaceMood.Mengejek) }
            },
            // Botol dan bekal kembali, Memet menguping.
            ["Cutscene BotolTimeline"] = new()
            {
                ["Aji"] = new[] { (0f, FaceMood.Netral), (1.9f, FaceMood.Senyum), (7.6f, FaceMood.Senang), (11.1f, FaceMood.Senyum) },
                ["Bima"] = new[] { (0f, FaceMood.Sedih), (2.9f, FaceMood.Kaget), (5.4f, FaceMood.Lega), (7.6f, FaceMood.Senang), (11.1f, FaceMood.Lega) },
                ["Memet"] = new[] { (0f, FaceMood.Kaget), (13.9f, FaceMood.Panik), (15.4f, FaceMood.Kecewa) }
            },
            ["Intro Bu Guru beri tugas"] = new()
            {
                ["Bu Ratna"] = new[] { (0f, Senyum), (6.3f, Netral), (12.6f, Senyum), (17.2f, Tegas), (25f, Netral) },
                ["Memet"] = new[] { (0f, Netral), (25.8f, Mengejek), (38f, Marah), (41.6f, Mengejek) },
                ["Radit"] = new[] { (0f, Netral), (34.6f, Kaget), (35.5f, Khawatir), (41.6f, Takut), (48.8f, Sedih) },
                ["Raka"] = new[] { (34.7f, Mengejek), (49f, Netral) },
                ["Aji"] = new[] { (0f, Netral), (35f, Khawatir) }
            },
            ["Perpustakaan Membaca"] = new()
            {
                ["Aji"] = new[] { (0f, Senyum), (4.2f, Netral), (7f, Kaget), (8f, Khawatir), (18f, Kecewa), (25.4f, Khawatir), (33.8f, Tegas) },
                ["Radit"] = new[] { (0f, Sedih), (7.2f, Khawatir), (10.3f, Takut), (17.9f, Sedih), (34f, Khawatir) },
                ["Memet"] = new[] { (26.9f, Mengejek) }
            },
            ["Memet Sampai"] = new()
            {
                ["Memet"] = new[] { (0f, Netral), (6.5f, Mengejek), (13f, Marah) }
            },
            ["Aji vs Memet"] = new()
            {
                ["Aji"] = new[] { (0f, Marah), (4.6f, Kecewa), (8.2f, Marah), (23.5f, Kaget), (24.8f, Khawatir) },
                ["Memet"] = new[] { (0f, Kaget), (4.6f, Mengejek), (11.9f, Marah), (16f, Mengejek), (22f, Kaget), (23.5f, Panik), (25.7f, Marah) },
                ["Radit"] = new[] { (0f, Khawatir), (12f, Takut), (22f, Kaget), (23.8f, Khawatir) },
                ["Raka"] = new[] { (0f, Netral), (12f, Khawatir), (23.3f, Kaget), (24.8f, Khawatir) }
            },
            ["Memet Pulang ke Rumah"] = new()
            {
                ["Memet"] = new[] { (0f, Marah), (10.8f, Kecewa), (14.2f, Kaget), (15.1f, Mengejek), (26.5f, Netral), (32f, Marah), (44.8f, Kecewa), (54f, Netral), (63.6f, Khawatir), (66.3f, Sedih), (73.2f, Senyum), (77.5f, Lega), (98.3f, Kecewa), (101f, Senyum) },
                ["Raka"] = new[] { (0f, Khawatir), (14.2f, Kecewa), (26.4f, Tegas), (32.1f, Kaget), (33f, Khawatir), (40.8f, Tegas), (49f, Sedih), (64f, Netral), (66.4f, Khawatir), (73.4f, Senyum), (89.3f, Khawatir) }
            },
            ["Berani Bercerita"] = new()
            {
                ["Bima"] = new[] { (0f, Khawatir), (7f, Takut), (13.5f, Khawatir), (40f, Netral), (45f, Lega) },
                ["Fatimah"] = new[] { (0f, Khawatir), (12.4f, Senyum), (17f, Netral), (45f, Tegas) },
                ["Raka"] = new[] { (0f, Khawatir), (16.5f, Kecewa), (22.9f, Netral) },
                ["Radit"] = new[] { (0f, Khawatir), (27.4f, Takut), (32f, Lega), (35f, Netral) },
                ["Aji"] = new[] { (0f, Netral), (7f, Khawatir), (22.9f, Netral), (31.3f, Tegas), (40.2f, Senyum) }
            },
            ["Masuk Bersama"] = new()
            {
                ["Aji"] = new[] { (0f, Tegas), (4.1f, Senyum) },
                ["Radit"] = new[] { (0f, Khawatir), (7.7f, Lega) },
                ["Raka"] = new[] { (0f, Netral), (7.6f, Senyum) }
            },
            ["Sapaan Bu Ratna"] = new()
            {
                ["Bu Ratna"] = new[] { (0f, Netral), (.8f, Kaget), (1.6f, Khawatir) }
            },
            ["Ruang BK"] = new()
            {
                ["Memet"] = new[] { (0f, Netral), (3.8f, Kaget), (5f, Khawatir), (6.5f, Marah), (20.7f, Kecewa), (26f, Khawatir), (35.7f, Marah), (41.5f, Netral), (48.3f, Kecewa), (58.4f, Sedih), (62.3f, Marah), (65.5f, Sedih) },
                ["Raka"] = new[] { (0f, Khawatir), (6.5f, Kaget), (8f, Khawatir), (16f, Kecewa), (21f, Sedih) },
                ["Bu Ratna"] = new[] { (0f, Netral), (6.5f, Khawatir), (20.7f, Tegas), (31.2f, Netral), (44.3f, Tegas), (52.7f, Khawatir) },
                ["Pak Damar"] = new[] { (0f, Netral), (25.9f, Tegas), (31.1f, Netral), (41.4f, Tegas), (48.2f, Netral) },
                ["Aji"] = new[] { (0f, Netral), (6.6f, Kaget), (8f, Khawatir), (35.8f, Kecewa), (48.2f, Netral), (58.4f, Khawatir) },
                ["Bima"] = new[] { (0f, Khawatir), (6.6f, Takut), (21f, Khawatir) },
                ["Radit"] = new[] { (0f, Khawatir), (31.1f, Sedih) }
            },
            ["Ruang BK - Satu Bangku"] = new()
            {
                ["Memet"] = new[] { (0f, Sedih), (11.4f, Khawatir), (17.9f, Sedih), (27.7f, Takut), (35.8f, Kecewa), (44.1f, Khawatir), (47.1f, Takut), (53.2f, Sedih), (69f, Netral), (107f, Khawatir), (119.8f, Lega), (124.9f, Sedih), (140.8f, Khawatir), (145.4f, Kaget), (146.6f, Khawatir), (160.2f, Kecewa), (170f, Sedih), (189f, Lega) },
                ["Ayah"] = new[] { (44f, Kecewa), (47f, Marah) },
                ["Ibu"] = new[] { (35.8f, Netral) },
                ["Aji"] = new[] { (0f, Khawatir), (69f, Netral), (125f, Sedih), (135f, Netral), (156.5f, Kaget), (157.5f, Khawatir), (193f, Senyum) },
                ["Raka"] = new[] { (0f, Khawatir), (27.7f, Takut), (35.8f, Sedih), (61.6f, Kecewa), (69f, Khawatir), (80.2f, Sedih), (94f, Lega), (98.4f, Tegas), (104f, Netral), (196f, Senyum) },
                ["Fatimah"] = new[] { (0f, Khawatir), (9f, Senyum), (11.5f, Khawatir), (190f, Lega) },
                ["Bima"] = new[] { (0f, Khawatir), (15.4f, Senyum), (22.2f, Khawatir), (62f, Sedih), (98.4f, Netral), (104.3f, Khawatir), (109f, Lega), (125f, Netral), (194f, Senyum) },
                ["Radit"] = new[] { (0f, Khawatir), (134.8f, Tegas), (141f, Netral), (194f, Senyum) },
                ["Bu Ratna"] = new[] { (0f, Khawatir), (68.9f, Senyum), (75f, Netral), (93f, Tegas), (104.3f, Khawatir), (119.6f, Senyum), (125f, Netral), (149.3f, Senyum), (160.3f, Khawatir), (193f, Senyum) },
                ["Pak Damar"] = new[] { (0f, Netral), (53.2f, Khawatir), (74.8f, Tegas), (80.2f, Netral), (85.7f, Tegas), (93f, Netral), (203.1f, Tegas), (206f, Senyum) },
                ["Sikka"] = new[] { (143.2f, Khawatir), (156.5f, Netral), (160.2f, Sedih), (176.4f, Takut), (182f, Khawatir), (189f, Netral), (193.4f, Lega), (200f, Senyum) }
            },
            ["Epilog"] = new()
            {
                ["Aji"] = new[] { (0f, Senyum), (7.6f, Senyum), (11.5f, Senang), (13.4f, Netral), (15.5f, Senyum), (18.8f, Senang), (21.8f, Senyum), (28f, Netral), (37f, Senyum), (42.4f, Senang), (47f, Senyum), (50.6f, Senang), (55.8f, Senyum), (59.6f, Senang), (66.3f, Kaget), (67.5f, Khawatir), (76f, Lega), (78f, Senyum), (86f, Senang), (95.2f, Khawatir), (99.3f, Kaget), (99.9f, Senang), (106f, Senyum), (113.5f, Senang), (116.5f, Senyum), (123.2f, Senang), (126f, Senyum), (132.2f, Senang), (133.8f, Senyum), (139.2f, Lega), (141f, Senyum) },
                ["Bima"] = new[] { (0f, Senyum), (7.6f, Senang), (12f, Senyum), (13.4f, Netral), (18.7f, Senang), (21.8f, Senyum), (28f, Netral), (37f, Senyum), (42.6f, Senang), (47f, Senyum), (50.6f, Netral), (53f, Kaget), (55f, Senang), (55.8f, Senyum), (61f, Senang), (65.9f, Kaget), (67.4f, Sedih), (71.6f, Kaget), (73.5f, Lega), (76f, Senyum), (77.8f, Sedih), (80f, Lega), (81.6f, Senyum), (84.8f, Senang), (86f, Khawatir), (92.6f, Lega), (94.4f, Tegas), (96.2f, Khawatir), (99.3f, Kaget), (100.6f, Senang), (106f, Senyum), (113.2f, Senang), (115.8f, Kaget), (117.4f, Lega), (118.6f, Senang), (121.8f, Senyum), (123.2f, Senang), (126f, Senyum), (130.4f, Senang), (133.8f, Senyum), (136f, Senang), (139.4f, Senyum) },
                ["Radit"] = new[] { (0f, Senyum), (13.4f, Khawatir), (16f, Netral), (18.9f, Senyum), (28f, Netral), (37f, Senyum), (42.8f, Senang), (47f, Senyum), (66.3f, Kaget), (67.5f, Khawatir), (76.2f, Lega), (86f, Senyum), (95.2f, Khawatir), (99.3f, Kaget), (99.9f, Senang), (106f, Senyum), (108f, Senang), (111f, Kaget), (112.6f, Senang), (116.5f, Senyum), (123.2f, Senang), (126f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Memet"] = new[] { (13f, Khawatir), (14f, Senyum), (16.2f, Khawatir), (18.7f, Kaget), (19.6f, Lega), (21.5f, Senyum), (24.5f, Senang), (28f, Netral), (32.9f, Senyum), (35f, Khawatir), (37.2f, Lega), (39.4f, Senyum), (42.2f, Kaget), (43.1f, Lega), (44.6f, Senyum), (47f, Senyum), (50.4f, Senang), (55.8f, Senyum), (59.2f, Senang), (66.3f, Kaget), (67.2f, Khawatir), (72f, Khawatir), (73.6f, Senyum), (76.6f, Senyum), (77.8f, Sedih), (81.5f, Lega), (82.7f, Senyum), (86f, Senang), (95.2f, Khawatir), (99.3f, Kaget), (99.9f, Senang), (106f, Senyum), (108.6f, Kaget), (110.8f, Senang), (115.2f, Senyum), (120.4f, Kaget), (121.4f, Senang), (126f, Lega), (130.4f, Senang), (133.8f, Senang), (138.6f, Lega), (141f, Senang), (145f, Lega) },
                ["Raka"] = new[] { (13f, Khawatir), (18.9f, Lega), (21.8f, Senyum), (28f, Netral), (37f, Senyum), (43.3f, Senang), (47f, Senyum), (55.8f, Tegas), (66.3f, Kaget), (67.5f, Khawatir), (76.2f, Lega), (86f, Senyum), (95.2f, Khawatir), (99.3f, Kaget), (99.9f, Senang), (106f, Senyum), (112.2f, Senang), (117f, Senyum), (123.2f, Senang), (126f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Fatimah"] = new[] { (13f, Senyum), (23f, Senang), (28f, Senyum), (41.7f, Senang), (47f, Senyum), (59f, Senang), (66.4f, Kaget), (67.5f, Khawatir), (76.2f, Senyum), (95.2f, Khawatir), (99.4f, Senang), (106f, Senyum), (113.6f, Senang), (126f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Sikka"] = new[] { (13f, Senyum), (23.6f, Senang), (28f, Senyum), (42.9f, Senang), (47f, Senyum), (60f, Senang), (66.4f, Kaget), (67.5f, Khawatir), (76.2f, Senyum), (95.2f, Khawatir), (99.4f, Senang), (106f, Senyum), (122f, Senang), (126f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Vivi"] = new[] { (0f, Senyum), (42.9f, Senang), (47f, Senyum), (59f, Senang), (66.4f, Kaget), (67.5f, Khawatir), (76.2f, Senyum), (99.4f, Senang), (106f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Laura"] = new[] { (0f, Senyum), (42.8f, Senang), (47f, Senyum), (59.5f, Senang), (66.4f, Kaget), (67.5f, Khawatir), (76.2f, Senyum), (99.4f, Senang), (106f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Nando"] = new[] { (28f, Senyum), (43f, Senang), (47f, Senyum), (55.8f, Tegas), (66.3f, Kaget), (67.5f, Khawatir), (76.2f, Senyum), (99.4f, Senang), (106f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Sahrul"] = new[] { (28f, Senyum), (43.2f, Senang), (47f, Senyum), (55.8f, Tegas), (66.3f, Kaget), (67.5f, Khawatir), (76.2f, Senyum), (99.4f, Senang), (106f, Senyum), (132.2f, Senang), (133.8f, Senyum) },
                ["Bu Ratna"] = new[] { (28f, Senyum), (33f, Senang), (37f, Senyum), (42f, Senang), (47f, Senyum), (59.4f, Senang), (66.4f, Kaget), (67.5f, Khawatir), (76.2f, Lega), (86f, Senyum), (99.4f, Senang), (126f, Senyum), (131.4f, Senang) },
                ["Pak Damar"] = new[] { (47f, Senyum), (59.6f, Senang), (66.4f, Kaget), (67.5f, Khawatir), (76.2f, Senyum), (99.4f, Senang), (126f, Senyum), (132.2f, Senang) }
            }
        };

        private static bool InRakaMeeting => SceneManager.GetSceneByName(Events.Level03PartTwoDirector.SceneName).isLoaded;

        // Level 3 bagian 2: semua berkumpul dan Raka minta maaf.
        private static readonly (string line, (string who, FaceMood mood)[] cast)[] RakaMeeting =
        {
            ("Kalian beneran datang semua", new[] { ("Raka", FaceMood.Khawatir), ("Aji", FaceMood.Senyum), ("Bima", FaceMood.Khawatir), ("Radit", FaceMood.Khawatir), ("Fatimah", FaceMood.Netral) }),
            ("Bim, Dit, maafin aku", new[] { ("Raka", FaceMood.Sedih), ("Aji", FaceMood.Netral), ("Bima", FaceMood.Sedih), ("Radit", FaceMood.Khawatir), ("Fatimah", FaceMood.Khawatir) }),
            ("Waktu itu aku sedih banget", new[] { ("Bima", FaceMood.Sedih), ("Raka", FaceMood.Sedih), ("Radit", FaceMood.Khawatir) }),
            ("Aku masih butuh waktu", new[] { ("Radit", FaceMood.Khawatir), ("Raka", FaceMood.Sedih), ("Bima", FaceMood.Netral) }),
            ("Yang penting sekarang kita ceritakan", new[] { ("Fatimah", FaceMood.Senyum), ("Raka", FaceMood.Lega), ("Radit", FaceMood.Lega) }),
            ("termasuk kesalahanku sendiri", new[] { ("Raka", FaceMood.Tegas), ("Aji", FaceMood.Senyum), ("Bima", FaceMood.Lega), ("Radit", FaceMood.Lega) }),
            ("Nggak ada yang harus cerita sendirian", new[] { ("Aji", FaceMood.Senyum), ("Raka", FaceMood.Lega), ("Bima", FaceMood.Senyum), ("Radit", FaceMood.Lega), ("Fatimah", FaceMood.Senyum) })
        };

        // Potongan kalimat -> ekspresi semua tokoh di adegan itu.
        private static readonly (string line, (string who, FaceMood mood)[] cast)[] Lines =
        {
            // Menyapa Bima di kelas
            ("bel istirahat udah bunyi", new[] { ("Bima", FaceMood.Senyum), ("Aji", FaceMood.Senyum) }),
            ("Yuk, Bim. Aku ikut", new[] { ("Aji", FaceMood.Senang), ("Bima", FaceMood.Senyum) }),
            ("aku ambil bekal sama botol minumku", new[] { ("Bima", FaceMood.Senang), ("Aji", FaceMood.Senyum) }),
            // Menemani Bima setelah bekalnya dirampas
            ("bekal sama botolku dibawa mereka", new[] { ("Bima", FaceMood.Sedih), ("Aji", FaceMood.Khawatir) }),
            ("Kamu nggak apa-apa, Bim", new[] { ("Aji", FaceMood.Khawatir), ("Bima", FaceMood.Sedih) }),
            ("itu bekal dari ibuku", new[] { ("Bima", FaceMood.Kecewa), ("Aji", FaceMood.Sedih) }),
            ("Tunggu di tempat ramai", new[] { ("Aji", FaceMood.Netral), ("Bima", FaceMood.Khawatir) }),
            ("Hati-hati, Ji", new[] { ("Bima", FaceMood.Khawatir), ("Aji", FaceMood.Senyum) }),
            // Tepat setelah perampasan di lorong
            ("aku bantu cari botolmu", new[] { ("Aji", FaceMood.Khawatir), ("Bima", FaceMood.Sedih) }),
            ("Dia pergi ke taman sama Raka", new[] { ("Bima", FaceMood.Kecewa), ("Aji", FaceMood.Khawatir) }),
            ("Kita cari di tempat aman", new[] { ("Aji", FaceMood.Senyum), ("Bima", FaceMood.Lega) }),
            // Menghadapi Memet dan Raka
            ("Mana barangnya Bima", new[] { ("Aji", FaceMood.Marah), ("Memet", FaceMood.Kaget), ("Raka", FaceMood.Kaget) }),
            ("Udah nggak ada sama kita", new[] { ("Memet", FaceMood.Mengejek), ("Raka", FaceMood.Khawatir), ("Aji", FaceMood.Marah) }),
            ("Kalian taruh di mana", new[] { ("Aji", FaceMood.Marah), ("Memet", FaceMood.Mengejek), ("Raka", FaceMood.Khawatir) }),
            ("Kita cuma bercanda", new[] { ("Raka", FaceMood.Senyum), ("Memet", FaceMood.Mengejek), ("Aji", FaceMood.Kecewa) }),
            ("Ngapain sih kamu ikut campur", new[] { ("Memet", FaceMood.Marah), ("Raka", FaceMood.Khawatir), ("Aji", FaceMood.Khawatir) }),
            // Memet mulai mengejar
            ("Jangan bikin masalah lagi", new[] { ("Raka", FaceMood.Khawatir), ("Memet", FaceMood.Marah), ("Aji", FaceMood.Khawatir) }),
            ("unggu dulu, Ji", new[] { ("Memet", FaceMood.Marah), ("Raka", FaceMood.Panik), ("Aji", FaceMood.Panik) }),
            ("awas kau, Ji", new[] { ("Memet", FaceMood.Marah), ("Aji", FaceMood.Panik) }),
            ("Jangan lari, Ji", new[] { ("Memet", FaceMood.Marah), ("Aji", FaceMood.Panik) }),
            ("Sudah aman di dekat orang dewasa", new[] { ("Aji", FaceMood.Lega), ("Memet", FaceMood.Kecewa) }),
            ("Kamu aman di sini", new[] { ("Ibu Kantin", FaceMood.Senyum), ("Aji", FaceMood.Lega) }),
            // Botol kembali (dialog cadangan bila cutscene tidak bisa dimuat)
            ("ini botol sama bekalmu", new[] { ("Aji", FaceMood.Senyum), ("Bima", FaceMood.Kaget) }),
            ("Ini botol dan bekalmu", new[] { ("Aji", FaceMood.Senyum), ("Bima", FaceMood.Kaget) }),
            ("Aku masih takut nanti diambil lagi", new[] { ("Bima", FaceMood.Takut), ("Aji", FaceMood.Khawatir) }),
            ("Makasih, Ji", new[] { ("Bima", FaceMood.Senang), ("Aji", FaceMood.Senyum) }),
            ("kita cerita ke Bu Ratna bareng", new[] { ("Aji", FaceMood.Senyum), ("Bima", FaceMood.Khawatir) }),
            ("Iya, aku mau", new[] { ("Bima", FaceMood.Lega), ("Aji", FaceMood.Senyum) }),
            // Melapor kepada Bu Ratna
            ("Memet dan Raka mengambil bekal dan botol Bima", new[] { ("Aji", FaceMood.Khawatir), ("Bima", FaceMood.Sedih), ("Bu Ratna", FaceMood.Kaget) }),
            ("Terima kasih sudah berani cerita", new[] { ("Bu Ratna", FaceMood.Senyum), ("Aji", FaceMood.Lega), ("Bima", FaceMood.Khawatir) }),
            ("Aku takut nanti kejadian lagi", new[] { ("Bima", FaceMood.Takut), ("Aji", FaceMood.Khawatir), ("Bu Ratna", FaceMood.Khawatir) }),
            ("Ibu akan menindaklanjuti", new[] { ("Bu Ratna", FaceMood.Senyum), ("Bima", FaceMood.Lega), ("Aji", FaceMood.Senyum) }),
            ("Membantu teman bukan berarti", new[] { ("Aji", FaceMood.Senyum), ("Bima", FaceMood.Senyum) })
        };

        private static (string who, FaceMood mood)[] cast = Array.Empty<(string, FaceMood)>();
        private static float expires;

        internal static void Clear() { cast = Array.Empty<(string, FaceMood)>(); expires = 0f; }

        /// <summary>Baris baru tampil: pasang ekspresi seluruh tokohnya. Baris tanpa naskah kembali ke tebakan otomatis.</summary>
        internal static void OnLine(string text)
        {
            Clear();
            var table = InLevelOne ? Lines : InRakaMeeting ? RakaMeeting : null;
            if (table == null) return;
            foreach (var entry in table)
            {
                if (text.IndexOf(entry.line, StringComparison.OrdinalIgnoreCase) < 0) continue;
                cast = entry.cast;
                expires = float.PositiveInfinity;
                return;
            }
        }

        /// <summary>Dialog ditutup: wajah tidak langsung datar, tetapi mereda beberapa detik kemudian.</summary>
        internal static void OnSilence()
        {
            if (float.IsPositiveInfinity(expires)) expires = Time.time + HoldAfterLine;
        }

        internal static FaceMood? OfLine(string[] names)
        {
            if (Time.time >= expires) return null;
            foreach (var (who, mood) in cast) if (Has(names, who)) return mood;
            return null;
        }

        internal static bool Knows(string timeline) => Beats.ContainsKey(timeline);

        internal static FaceMood? OfTimeline(string timeline, double time, string[] names, string scene)
        {
            if (timeline == "Istirahat" && scene == "Cutscene perkenalan kelas") timeline = "Istirahat Prolog";
            if (!Beats.TryGetValue(timeline, out var actors)) return null;
            foreach (var actor in actors)
            {
                if (!Has(names, actor.Key)) continue;
                FaceMood? found = null;
                foreach (var (at, mood) in actor.Value) if (time >= at) found = mood;
                return found;
            }
            return null;
        }

        private static bool Has(string[] names, string who)
        {
            foreach (string name in names) if (string.Equals(name, who, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
