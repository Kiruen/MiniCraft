using CSharpGL;
using IrrKlang;
using MiniCraft.Core.Game;
using MiniCraft.Core.GUI;
using MiniCraft.Windows;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MiniCraft.Core
{
    public partial class FormMain : Form
    {
        private HelperForm helper;
        private CompoundForm compoundForm;
        //private MLabel label;

        public FormMain()
        {
            InitializeComponent();
            this.winGLCanvas1.OpenGLDraw += winGLCanvas1_OpenGLDraw;
            this.winGLCanvas1.AfterRenderingDraw += WinGLCanvas1_AfterRenderingDraw;
            this.winGLCanvas1.Resize += winGLCanvas1_Resize;
            winGLCanvas1.MouseEnter += (sender, args) => UpdatePointerCapture();
            Activated += (sender, args) => UpdatePointerCapture();
            Deactivate += (sender, args) => ReleasePointer();
            LocationChanged += (sender, args) => UpdatePointerCapture();
            FormClosed += (sender, args) => ReleasePointer();
            panel_command.Parent = this;

            this.bagUIBox.Paint += BagUIBox_Paint;

            //this.panel_inGame.BackColor = Color.FromArgb(100, 200, 200, 200);

            //helper = new HelperForm();
            //helper.Show();

            compoundForm = new CompoundForm();
            Controls.Add(compoundForm);
            compoundForm.Hide();
            compoundForm.VisibleChanged += (sender, args) => UpdatePointerCapture();

            //SetFormHotKey();
        }

        //重写按键事件，只控制UI模块，不涉及到游戏内的控制
        const int WM_KEYDOWN = 0x100;
        const int WM_KEYUP = 0x101;
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (msg.Msg == WM_KEYDOWN && canRender)
            {
                if ((msg.LParam.ToInt64() & (1L << 30)) != 0 &&
                    (keyData == Keys.Escape || (!cmd_Text.Visible &&
                    (keyData == Keys.E || keyData == Keys.K || keyData == Keys.T || keyData == Keys.Oem2))))
                    return true;
                if (keyData == Keys.Escape)
                {
                    if (cmd_Text.Visible) SwitchCommandLine();
                    else if (compoundForm.Visible) compoundForm.Switch();
                    else SwitchPausePanel();
                    return true;
                }
                else if (!panel_inGame.Visible && !compoundForm.Visible &&
                    !cmd_Text.Visible && (keyData == Keys.T || keyData == Keys.Oem2))
                {
                    SwitchCommandLine();
                    return true;
                }
                else if (!panel_inGame.Visible && !cmd_Text.Visible && keyData == Keys.K)
                {
                    compoundForm.Switch();
                    return true;
                }
                else if (keyData == Keys.F3)
                {
                    if ((msg.LParam.ToInt64() & (1L << 30)) == 0) showDebug = !showDebug;
                    return true;
                }
                else if (keyData == Keys.E && !cmd_Text.Visible && !panel_inGame.Visible && !compoundForm.Visible)
                {
                    catalogOpen = true;
                    UpdatePointerCapture();
                    try
                    {
                        using (var catalog = new BuildingCatalogForm(GameState.player.Bag))
                            catalog.ShowDialog(this);
                    }
                    finally
                    {
                        catalogOpen = false;
                        UpdatePointerCapture();
                    }
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void WinGLCanvas1_AfterRenderingDraw(object sender, PaintEventArgs e)
        {
            if (!canRender) return;
            if (pointerCaptured) GameplayCanvas.SuppressCursor();
            //helper.Text = ";
            //Text = $"{GameState.chunkInFrustumCount} {GameState.visibleVoxelCount}";
            if (showDebug) TextBoard.Draw(e.Graphics,
                $@"FPS: {Math.Round(winGLCanvas1.FPS, 2)}", //Timer:{winGLCanvas1.TimerTriggerInterval}",
                $@"Choosing: {GameState.ChosingObj}",
                $@"Pos: {GameState.currPosition} / Standing: { GameState.currChunk }",
                $@"Looking: {GameState.chosingChunk}",
                $@"ChunkCount:{ GameState.chunkInFrustumCount} BlockCount:{ GameState.visibleVoxelCount}"
            );
            bagUIBox.Invalidate();
            //if(winGLCanvas1.FPS >= 30)
            //    Thread.Sleep(33 - (int)(Time.DeltaTime * 1000));

            //e.Graphics.DrawImage(WorldNode.tex.GetImage(Width, Height), 0, 0);
            //WorldNode.depthFrame.Dispose();
            //WorldNode.tex.Dispose();
        }

        private void BagUIBox_Paint(object sender, PaintEventArgs e)
        {
            GameState.player?.Bag.Render(e.Graphics, bagUIBox.ClientRectangle);
        }

        private void FormMain_Load(object sender, EventArgs e)
        {
            GameState.InitializeBase(this, winGLCanvas1);
            GameState.InitializeGameContainer();
            GameState.InitializeActions();
            GameState.InitializEventHandlers();
            UpdateMapsSelector();
            UpdateAll();
        }

        bool canRender = false;
        private bool showDebug;
        private bool smokeTest;
        private string smokeMap;
        private string smokeReport;
        internal int SmokeFrames { get; private set; }
        internal string RenderSample { get; private set; }
        internal string StressSample { get; private set; }
        private double sampledMilliseconds;
        private readonly List<double> stressPaintMs = new List<double>(120);
        private readonly List<double> stressIntervalMs = new List<double>(120);
        private long lastStressFrame;
        private vec3 stressStart;
        private int initialBatches;
        private int stressEdits;
        private Chunk lightFixture;
        private int lightFrame;
        private double unlitBrightness;
        internal bool SmokePassed { get; private set; }

        internal void EnableSmokeTest(string mapPath, string reportPath)
        {
            smokeTest = true;
            smokeMap = mapPath;
            smokeReport = reportPath;
            Shown += async (sender, args) =>
            {
                button_singlePlayer_Click(sender, args);
                await StartGameAsync(mapPath);
            };
        }
        object drawSyncObj = new object();
        int cmdCount = 0;
        private void winGLCanvas1_OpenGLDraw(object sender, PaintEventArgs e)
        {
            //不需要加锁！此Timer是单线程的！
            if (!canRender) return;
            long drawStarted = System.Diagnostics.Stopwatch.GetTimestamp();
            Time.MainTimeLinePropel();

            ActionList list = GameState.actionList;
            if (list != null)
            {
                vec4 clearColor = GameState.scene.ClearColor;
                GL.Instance.ClearColor(clearColor.x, clearColor.y, clearColor.z, clearColor.w);
                GL.Instance.Clear(GL.GL_COLOR_BUFFER_BIT | GL.GL_DEPTH_BUFFER_BIT | GL.GL_STENCIL_BUFFER_BIT);

                if (smokeTest && SmokeFrames == 19)
                {
                    gpuSample = new Query();
                    gpuSample.BeginQuery(QueryTarget.TimeElapsed);
                }
                list.Act(new ActionParams(Viewport.GetCurrent()));
                if (gpuSample != null && SmokeFrames == 19)
                    gpuSample.EndQuery(QueryTarget.TimeElapsed);
            }
            //if (winGLCanvas1.FPS >= 25)
            //    Thread.Sleep(40 - (int)(Time.DeltaTime * 1000));

            Time.MainTimeLinePause();
            if (smokeTest && GameState.chunkInFrustumCount > 0)
                SmokeFrames++;
            if (smokeTest && SmokeFrames >= 6 && SmokeFrames <= 30)
            {
                sampledMilliseconds += MRenderAction.RenderMilliseconds;
                if (SmokeFrames == 30)
                {
                    RenderSample = $"Frame 30: {MRenderAction.Instances} terrain instances, {MRenderAction.Draws} terrain draws, {GameState.visibleVoxelCount} visible voxels. Mean render submission frames 6-30: {sampledMilliseconds / 25:F2} ms";
                    RenderSample += $". Surface faces {MRenderAction.SurfaceFaces} -> {MRenderAction.SurfaceQuads} quads";
                    RenderSample += $". Renderer: {GL.Instance.GetString(GL.GL_RENDERER)}";
                    if (gpuSample != null)
                    {
                        RenderSample += $". GPU frame 20: {gpuSample.SampleCount()/1000000.0:F2} ms";
                        gpuSample.Dispose();
                        gpuSample = null;
                    }
                    SaveSmokeFrame();
                }
            }
            if (smokeTest && SmokeFrames >= 30 && !SmokePassed)
                AdvanceSmoke(drawStarted);
        }

        private void StartStress()
        {
            stressStart = GameState.player.WorldPosition;
            initialBatches = GameState.currWorld.ChunkCache.LoadedBatches;
            PhysicsEngine.GravityOn = false;
            GameState.player.Physics.Velocity = new vec3(0);
            lastStressFrame = System.Diagnostics.Stopwatch.GetTimestamp();
        }

        private void AdvanceSmoke(long started)
        {
            var cache = GameState.currWorld.ChunkCache;
            if (lastStressFrame == 0)
            {
                StartStress();
                return;
            }
            if (lightFixture == null)
            {
                int step = stressPaintMs.Count;
                if (step < 120)
                {
                    stressPaintMs.Add(ToMilliseconds(System.Diagnostics.Stopwatch.GetTimestamp() - started));
                    stressIntervalMs.Add(ToMilliseconds(started - lastStressFrame));
                    lastStressFrame = started;
                    var position = stressStart + new vec3(step * 0.58f, 0, 0);
                    GameState.player.WorldPosition = position;
                    GameState.MainCamera.Target = GameState.MainCamera.Position + new vec3(1, -0.15f, 0.4f);
                    if (step % 6 == 0)
                    {
                        var edit = position + new vec3(0, -3, 2);
                        var chunk = GameState.currWorld[edit];
                        if (!chunk.Temporary)
                        {
                            var voxel = chunk[edit];
                            if (voxel != VoxelBase.None && voxel is Block)
                                voxel.OnDestroy(null, new MEventArgs());
                            else
                                chunk[edit] = AssetManager.GenVoxel(1);
                            stressEdits++;
                        }
                    }
                    return;
                }
                if (cache.IsLoading) return;
                var batches = cache.LoadedBatches - initialBatches;
                if (batches < 1 || stressEdits < 1)
                    throw new InvalidOperationException("The stress route did not exercise streaming and edits.");
                StressSample = $"Stress {stressPaintMs.Count} frames, {batches} streaming batches, {stressEdits} edits. " +
                    $"GL callback P95 {Percentile95(stressPaintMs):F2} ms, max {stressPaintMs.Max():F2} ms. " +
                    $"Frame interval P95 {Percentile95(stressIntervalMs):F2} ms, max {stressIntervalMs.Max():F2} ms.";
                lightFixture = GameplaySmoke.CreateLightFixture();
                return;
            }

            if (++lightFrame == 6)
            {
                unlitBrightness = SaveSmokeFrame("-dark");
                lightFixture[-1, 1, 2] = AssetManager.GenVoxel(VoxelLighting.Lantern);
            }
            else if (lightFrame == 12)
            {
                double brightness = SaveSmokeFrame("-lit");
                if (brightness < unlitBrightness + 8)
                    throw new InvalidOperationException($"The test wall did not visibly brighten ({unlitBrightness:F1} -> {brightness:F1}).");
                StressSample += $" Lamp GPU readback {unlitBrightness:F1} -> {brightness:F1} RGB mean.";
                GameplaySmoke.VerifyLighting(lightFixture);
                GameplaySmoke.VerifyMovement(lightFixture);
                GameplaySmoke.Verify(smokeMap);
                SmokePassed = true;
                BeginInvoke(new Action(Close));
            }
        }

        private static double ToMilliseconds(long ticks) => ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        private static double Percentile95(List<double> samples) =>
            samples.OrderBy(value => value).ElementAt((int)Math.Ceiling(samples.Count * 0.95) - 1);

        private Query gpuSample;
        private double SaveSmokeFrame(string suffix = "")
        {
            int width = winGLCanvas1.ClientSize.Width;
            int height = winGLCanvas1.ClientSize.Height;
            using (var image = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                var data = image.LockBits(new Rectangle(0, 0, width, height), System.Drawing.Imaging.ImageLockMode.WriteOnly, image.PixelFormat);
                try { GL.Instance.ReadPixels(0, 0, width, height, GL.GL_BGRA, GL.GL_UNSIGNED_BYTE, data.Scan0); }
                finally { image.UnlockBits(data); }
                image.RotateFlip(RotateFlipType.RotateNoneFlipY);
                image.Save(Path.ChangeExtension(smokeReport, null) + suffix + ".png", System.Drawing.Imaging.ImageFormat.Png);
                double total = 0;
                for (int y = -3; y <= 3; y++)
                for (int x = -3; x <= 3; x++)
                {
                    var pixel = image.GetPixel(width / 2 + x * Math.Min(18, width / 8),
                        height / 2 + y * Math.Min(18, height / 8));
                    total += (pixel.R + pixel.G + pixel.B) / 3.0;
                }
                return total / 49;
            }
        }

        //void control_MouseUp(object sender, GLMouseEventArgs e)
        //{
        //    MessageBox.Show(string.Format("This is a message from {0}!", sender));
        //}

        void winGLCanvas1_Resize(object sender, EventArgs e)
        {
            UpdateAll();
        }

        private void CenterizeControls()
        {
            try
            {
                int width = winGLCanvas1.Width, height = winGLCanvas1.Height;
                GameState.scene.Camera.AspectRatio = (float)width / Math.Max(1, height);
                var crossHair = GameState.gameContainer.crossHair;
                if (crossHair != null)
                {
                    crossHair.Parent.Width = width;
                    crossHair.Parent.Height = height;
                    crossHair.Location = new GUIPoint((width - crossHair.Width) / 2, (height - crossHair.Height) / 2);
                }
                //bagUIBox.Location = new Point((width - bagUIBox.Width) / 2, height - bagUIBox.Height);
                bagUIBox.Width = Math.Min(433, width);
                CenterizeControl(bagUIBox, winGLCanvas1, 0.5f, 1);
                CenterizeControl(panel_mapSelect, winGLCanvas1);
            }
            catch { }
        }

        protected void CenterizeControl(Control ctrl, Control _base, float u = 0.5f, float v = 0.5f)
        {
            ctrl.Location = new Point((int)((_base.Width - ctrl.Width) * u), (int)((_base.Height - ctrl.Height) * v));
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel || smokeTest || GameState.currWorld == null || AssetManager.ChunkFileManager == null)
                return;
            if (GameState.currWorld.ChunkCache.IsLoading)
            {
                e.Cancel = true;
                ReleasePointer();
                MessageBox.Show(this, "正在加载区块，请稍后再退出。");
                UpdatePointerCapture();
                return;
            }
            try
            {
                GameState.OnGameExit();
            }
            catch (Exception error)
            {
                e.Cancel = true;
                ReleasePointer();
                MessageBox.Show(this, error.Message, "保存失败，已取消退出", MessageBoxButtons.OK, MessageBoxIcon.Error);
                UpdatePointerCapture();
            }
        }

        private bool pointerCaptured, catalogOpen;

        protected override void WndProc(ref Message message)
        {
            // Child controls such as the hotbar can ask the parent for their cursor.
            if (pointerCaptured && message.Msg == 0x0020 && (message.LParam.ToInt64() & 0xffff) == 1)
            {
                GameplayCanvas.SuppressCursor();
                message.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref message);
        }

        internal static bool ShouldCapturePointer(bool playing, bool active, bool menuOpen, bool smoke) =>
            playing && active && !menuOpen && !smoke;

        private void UpdatePointerCapture()
        {
            bool menuOpen = catalogOpen || panel_inGame.Visible || panel_command.Visible || compoundForm?.Visible == true;
            var viewport = winGLCanvas1.RectangleToScreen(winGLCanvas1.ClientRectangle);
            if (!ShouldCapturePointer(canRender, ActiveForm == this && WindowState != FormWindowState.Minimized,
                    menuOpen, smokeTest) || viewport.Width < 3 || viewport.Height < 3)
            {
                ReleasePointer();
                return;
            }

            var center = new Point(viewport.Left + viewport.Width / 2, viewport.Top + viewport.Height / 2);
            if (pointerCaptured && Cursor.Clip == viewport) return;
            if (!pointerCaptured)
            {
                GameState.manipulater.SyncLookAngles();
                pointerCaptured = true;
            }
            Cursor.Clip = viewport;
            GameState.manipulater.LookCenter = center;
            Cursor.Position = center;
            Input.GameplayEnabled = true;
            winGLCanvas1.Focus();
            winGLCanvas1.SetGameplayCursorHidden(true);
        }

        private void ReleasePointer()
        {
            if (!pointerCaptured) return;
            pointerCaptured = false;
            GameState.manipulater.LookCenter = null;
            Input.ReleaseGameplay();
            Cursor.Clip = Rectangle.Empty;
            winGLCanvas1.SetGameplayCursorHidden(false);
        }

        private void button_saveAndExit_Click(object sender, EventArgs e)
        {
            Close();
        }

        private async void button_startGame_Click(object sender, EventArgs e)
        {
            if (listView_mapSelector.SelectedItems.Count == 0)
            {
                MessageBox.Show("请选择地图！");
                return;
            }
            await StartGameAsync(AssetManager.GetNBTFilePath(listView_mapSelector.SelectedItems[0].Text));
        }

        private async Task StartGameAsync(string mapPath)
        {
            AssetManager.LoadMapFile(mapPath);

            GameState.InitializePlayer();
            
            panel_singlePlayer.Visible = false;

            //Cursor.Position = new Point(0, 0);
            winGLCanvas1.TimerTriggerInterval = int.MaxValue;
            //winGLCanvas1.RenderTrigger = RenderTrigger.Manual;
            await GameState.gameContainer.TestCreate();

            //PhysicsEngine.PhysicsTimer.Start();

            //helper.Match(GameState.scene.RootNode);
            //helper.Match(GameState.scene.RootControl);
            winGLCanvas1.TimerTriggerInterval = 16;

            canRender = true;
            bagUIBox.Visible = true;
            bagUIBox.Parent = winGLCanvas1;
            UpdatePointerCapture();
            //winGLCanvas1.RenderTrigger = RenderTrigger.TimerBased;
            //MessageBox.Show(GL.Instance.GetString(GL.GL_VERSION));
        }

        private void button_singlePlayer_Click(object sender, EventArgs e)
        {
            panel_mainMenu.Visible = false;
            panel_singlePlayer.Visible = true;
            panel_singlePlayer.BringToFront();
        }

        private void UpdateAll()
        {
            UpdateCommandLine();
            CenterizeControls();
            UpdatePointerCapture();
        }

        private void UpdateMapsSelector()
        {
            listView_mapSelector.Items.Clear();
            Directory.CreateDirectory(AssetManager.GetNBTFilePath());
            listView_mapSelector.Items.AddRange(
                Directory.GetFiles(AssetManager.GetNBTFilePath(), "*.nbt")
            .Where(f => new FileInfo(f).Length > 0)
            .Select(f =>
            {
                var info = new FileInfo(f);
                return new ListViewItem(new[] { Path.GetFileNameWithoutExtension(info.Name), $"{info.Length / 1024.0f} kb", info.LastWriteTime.ToString() });
            })
            .ToArray());
        }

        private void UpdateCommandLine()
        {
            panel_command.Width = winGLCanvas1.Width;
            CenterizeControl(panel_command, winGLCanvas1, 0.5f, 1);
        }

        private void button_resume_Click(object sender, EventArgs e)
        {
            SwitchPausePanel();
        }

        private void textBox1_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                Commander.Parse(cmd_Text.Text);
                SwitchCommandLine();
            }
        }

        private void SwitchCommandLine()
        {
            //panel_command.TopLevelControl
            panel_command.Visible = !panel_command.Visible;
            if (panel_command.Visible)
            {
                panel_command.BringToFront();
                cmd_Text.Focus();
            }
            else
            {
                cmd_Text.Clear();
            }
            UpdatePointerCapture();
        }

        private void SwitchPausePanel()
        {
            panel_inGame.Visible = !panel_inGame.Visible;
            if (panel_inGame.Visible)
                panel_inGame.BringToFront();
            UpdatePointerCapture();
        }

        private void FormMain_KeyUp(object sender, KeyEventArgs e)
        {

        }

        //HotKeys hotkeys;
        //private void SetFormHotKey()
        //{
        //    hotkeys = new HotKeys(Handle);
        //    //TODO:写入配置文件中,封装此类操作
        //    hotkeys.Register(HKModifiers.None, Keys.Escape, SwitchPausePanel);
        //    hotkeys.Register(HKModifiers.None, Keys.Oem2, SwitchCommandLine);
        //    hotkeys.Register(HKModifiers.None, Keys.T, SwitchCommandLine);
        //    hotkeys.Register(HKModifiers.None, Keys.K, compoundForm.Switch);
        //}
    }
}
