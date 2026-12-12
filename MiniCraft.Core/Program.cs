using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MiniCraft.Core
{
    static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 0)
            {
                Application.Run(new FormMain());
                return 0;
            }

            if (args.Length != 3 || args[0] != "--smoke")
                return 2;

            var reportPath = Path.GetFullPath(args[2]);
            var testSaveDirectory = Path.Combine(AssetManager.GetNBTFilePath(), ".smoke");
            var mapCopy = Path.Combine(testSaveDirectory, Guid.NewGuid().ToString("N") + ".nbt");
            try
            {
                Directory.CreateDirectory(testSaveDirectory);
                File.Copy(AssetManager.GetNBTFilePath(args[1]), mapCopy);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                using (var form = new FormMain())
                {
                    Exception uiError = null;
                    Application.ThreadException += (sender, eventArgs) =>
                    {
                        uiError = eventArgs.Exception;
                        File.WriteAllText(args[2], uiError.ToString());
                        Application.ExitThread();
                    };
                    form.EnableSmokeTest(mapCopy, reportPath);
                    Application.Run(form);
                    if (uiError != null)
                        return 1;
                    if (!form.SmokePassed)
                        throw new InvalidOperationException("Game closed before completing the gameplay smoke test.");
                    File.WriteAllLines(args[2], new[]
                    {
                        $"PASS {args[1]}: {form.SmokeFrames} world frames",
                        form.RenderSample,
                        form.StressSample,
                        "PASS gameplay: collect, craft, place, reject invalid placement, doors, save and reload",
                        "PASS movement: 30/60 Hz, diagonal speed, jump, landing, flight and wall sliding",
                        "PASS lighting: skylight, 14/15-level emitters, attenuation, opaque blocking and removal",
                        $"PASS {Game.BuildingMaterial.Catalog.Count} catalog materials: textures, GPU meshes, inventory and save",
                        "PASS pointer capture rules: gameplay, menus, inactive window and smoke mode"
                    });
                }
                return 0;
            }
            catch (Exception error)
            {
                File.WriteAllText(args[2], error.ToString());
                return 1;
            }
            finally
            {
                File.Delete(mapCopy);
                File.Delete(mapCopy + ".bak");
            }
        }
    }
}
