using UnityEngine;
using TowerDefense.Audio;

namespace TowerDefense.Test
{
    /// <summary>
    /// Audio 子系统测试组件
    /// 附加到场景任意 GameObject 上，按 F8 运行测试。
    /// 自动创建 AudioManager 实例并验证其行为。
    /// </summary>
    public class TestAudio : MonoBehaviour
    {
        public KeyCode testKey = KeyCode.F8;

        private void Update()
        {
            if (Input.GetKeyDown(testKey))
                RunAllTests();
        }

        // ─── 入口 ────────────────────────────────────────

        private void RunAllTests()
        {
            Debug.Log("=== TestAudio: Audio Subsystem Test ===");
            int passed = 0;
            int failed = 0;

            if (Test01_SingletonCreation()) passed++; else failed++;
            if (Test02_AudioSourceConfig()) passed++; else failed++;
            if (Test03_VolumeSettings()) passed++; else failed++;
            if (Test04_SFXPool()) passed++; else failed++;
            if (Test05_DuplicateProtection()) passed++; else failed++;

            Debug.Log($"=== TestAudio: {passed} passed, {failed} failed ===");

            // Cleanup: remove the AudioManager we created
            var am = GetComponent<AudioManager>();
            if (am != null) DestroyImmediate(am);
        }

        // ─── 测试 1: 单例创建 ────────────────────────────

        private bool Test01_SingletonCreation()
        {
            // 清除可能残留的 AudioManager 实例
            var existing = FindObjectOfType<AudioManager>();
            if (existing != null)
                DestroyImmediate(existing);

            // 自己创建 AudioManager 实例
            var audio = gameObject.AddComponent<AudioManager>();

            bool hasInstance = AudioManager.Instance != null;
            bool isSelf = AudioManager.Instance == audio;

            bool ok = hasInstance && isSelf;
            Debug.Log($"[TestAudio] Singleton creation: {(ok ? "PASS" : "FAIL")} " +
                      $"(Instance={(hasInstance ? "set" : "null")}, " +
                      $"self={(isSelf ? "yes" : "no")})");
            return ok;
        }

        // ─── 测试 2: AudioSource 组件的创建和配置 ─────────

        private bool Test02_AudioSourceConfig()
        {
            var audio = AudioManager.Instance;
            if (audio == null) { Debug.Log("[TestAudio] AudioSource config: FAIL (no instance)"); return false; }

            var sources = audio.GetComponents<AudioSource>();

            // 应有至少 4 个 AudioSource: 1 BGM + 3 SFX
            if (sources.Length < 4)
            {
                Debug.Log($"[TestAudio] AudioSource config: FAIL (expected >=4, got {sources.Length})");
                return false;
            }

            int bgmCount = 0;
            int sfxCount = 0;
            int badConfig = 0;

            foreach (var src in sources)
            {
                if (src.loop)
                {
                    // BGM 源: loop=true, playOnAwake=false
                    bgmCount++;
                    if (src.playOnAwake)
                        badConfig++;
                }
                else
                {
                    // SFX 源: loop=false, playOnAwake=false
                    sfxCount++;
                    if (src.playOnAwake)
                        badConfig++;
                }
            }

            bool bgmOk = bgmCount == 1;
            bool sfxOk = sfxCount >= 3;
            bool configOk = badConfig == 0;

            bool ok = bgmOk && sfxOk && configOk;
            Debug.Log($"[TestAudio] AudioSource config: {(ok ? "PASS" : "FAIL")} " +
                      $"(bgm=[{bgmCount}] loop, sfx=[{sfxCount}] no-loop, " +
                      $"badConfig=[{badConfig}] playOnAwake)");
            return ok;
        }

        // ─── 测试 3: 音量设置 ─────────────────────────────

        private bool Test03_VolumeSettings()
        {
            var audio = AudioManager.Instance;
            if (audio == null) { Debug.Log("[TestAudio] Volume settings: FAIL (no instance)"); return false; }

            // 设置不同的值
            audio.SetBGMVolume(0.3f);
            audio.SetSFXVolume(0.7f);

            var sources = audio.GetComponents<AudioSource>();
            bool bgmOk = false;
            int sfxOkCount = 0;

            foreach (var src in sources)
            {
                if (src.loop)
                {
                    // BGM 源应使用 SetBGMVolume 的值
                    bgmOk = Mathf.Approximately(src.volume, 0.3f);
                }
                else if (Mathf.Approximately(src.volume, 0.7f))
                {
                    // SFX 源应使用 SetSFXVolume 的值
                    sfxOkCount++;
                }
            }

            bool ok = bgmOk && sfxOkCount >= 3;
            Debug.Log($"[TestAudio] Volume settings: {(ok ? "PASS" : "FAIL")} " +
                      $"(BGM volume=0.3 => {(bgmOk ? "ok" : "mismatch")}, " +
                      $"SFX volume=0.7 => matched {sfxOkCount}/3)");
            return ok;
        }

        // ─── 测试 4: SFX 池的获取和回收 ───────────────────

        private bool Test04_SFXPool()
        {
            var audio = AudioManager.Instance;
            if (audio == null) { Debug.Log("[TestAudio] SFX pool: FAIL (no instance)"); return false; }

            // 创建内存中测试用的 AudioClip (不需要实际音频文件)
            AudioClip dummyClip = AudioClip.Create("TestSFX", 44100, 1, 44100, false);
            if (dummyClip == null)
            {
                Debug.Log("[TestAudio] SFX pool: FAIL (could not create dummy clip)");
                return false;
            }

            int beforeCount = audio.GetComponents<AudioSource>().Length;

            // 多次 PlaySFX 验证池的获取和回收
            for (int i = 0; i < 5; i++)
            {
                audio.PlaySFX(dummyClip);
            }

            int afterCount = audio.GetComponents<AudioSource>().Length;

            // 验证池回收是否稳定: 不应创建新 AudioSource
            bool countStable = afterCount == beforeCount;

            // 验证回收后的 SFX 源配置未被污染
            var sources = audio.GetComponents<AudioSource>();
            int misconfigured = 0;
            foreach (var src in sources)
            {
                if (!src.loop && (src.loop != false || src.playOnAwake != false))
                    misconfigured++;
            }

            bool configOk = misconfigured == 0;

            bool ok = countStable && configOk;
            Debug.Log($"[TestAudio] SFX pool: {(ok ? "PASS" : "FAIL")} " +
                      $"(count: {beforeCount} -> {afterCount}, " +
                      $"stable={(countStable ? "yes" : "no")}, " +
                      $"config={(configOk ? "ok" : $"{misconfigured} bad")})");

            DestroyImmediate(dummyClip);
            return ok;
        }

        // ─── 测试 5: 重复单例保护 ─────────────────────────

        private bool Test05_DuplicateProtection()
        {
            // 当前 AudioManager 实例已存在 (来自前面测试)
            var first = AudioManager.Instance;
            if (first == null) { Debug.Log("[TestAudio] Duplicate protection: FAIL (no base instance)"); return false; }

            // 在同一 GameObject 上添加第二个 AudioManager
            // 其 Awake 应检测到 instance != null 并销毁自身
            var second = gameObject.AddComponent<AudioManager>();

            // 验证 Instance 仍然是第一个
            bool instanceUnchanged = AudioManager.Instance == first;

            // 验证第二个是否被销毁 (GetComponents 应只返回一个)
            int count = GetComponents<AudioManager>().Length;
            bool onlyOneLeft = count == 1;

            bool ok = instanceUnchanged && onlyOneLeft;
            Debug.Log($"[TestAudio] Duplicate protection: {(ok ? "PASS" : "FAIL")} " +
                      $"(instance unchanged={(instanceUnchanged ? "yes" : "no")}, " +
                      $"AudioManager count={count})");
            return ok;
        }
    }
}
