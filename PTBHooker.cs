using System;
using System.Collections;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PTBnv
{
    using ClassHook;
    using Utils;

    [BepInPlugin("frankslu.offline.login", "PTBHooker", "1.0.0")]
    public class PTBHooker : BaseUnityPlugin
    {
        private void Awake()
        {
            PluginLogger.Initialize(Logger); // ← 这里的 Logger 是 BepInEx 自带的

            // 现在可以使用了
            PluginLogger.LogInfo("插件已启动");

            try
            {
                var harmony = new Harmony("frankslu.offline.login");
                //harmony.PatchAll(typeof(DownloadLoginInfo_DownloadIEnumerator_Patch));
                //harmony.PatchAll(typeof(AnnunciatorBoards_DownloadBoardInfo_Patch));
                //harmony.PatchAll(typeof(PlayerInfo_Update_Patch));
                //harmony.PatchAll(typeof(StartSceneManager_UrlIsExist_Patch));

                Harmony.CreateAndPatchAll(typeof(PTBHooker).Assembly);
                PluginLogger.LogInfo("PTBHooker loaded & patched.");
            }
            catch (Exception e)
            {
                PluginLogger.LogError("Patch init failed: " + e);
            }
        }

        private IEnumerator LogObjectsCoroutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(5f);

                try
                {
                    LogAllAssemblyCSharpObjects();
                }
                catch (Exception e)
                {
                    PluginLogger.LogError($"LogObjects error: {e}");
                }
            }
        }

        private void LogAllAssemblyCSharpObjects()
        {
            var allObjects = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>();

            using (StreamWriter writer = new StreamWriter("D:\\PTBTest\\Objects.log", false)) // false = 覆盖写入
            {
                writer.WriteLine($"=== Assembly-CSharp Objects Log ===");
                writer.WriteLine($"Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine($"Total MonoBehaviours: {allObjects.Length}");
                writer.WriteLine();

                int count = 0;
                foreach (var obj in allObjects)
                {
                    //if (obj.GetType().Assembly.GetName().Name == "Assembly-CSharp")
                    {
                        writer.WriteLine($"{obj.GetType().Name} on {obj.gameObject.name}");
                        count++;
                    }
                }

                writer.WriteLine();
                writer.WriteLine($"Assembly-CSharp objects count: {count}");
            }

            PluginLogger.LogInfo($"已记录 {allObjects.Length} 个对象到文件");
        }
    }
}
