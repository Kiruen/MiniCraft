using CSharpGL;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MiniCraft.Core.Game
{
    public enum SpecialInput
    {
        Wheel = 1,

    }

    public class InputState
    {
        public int TimeEachPause = 1;
        public int PauseRemainingTime;
        public bool Released;
        public bool Pressed { get => PauseRemainingTime > 0; }
        public int LastingTimeElapsed;
        //用户锁，用于某些复杂条件下的锁定动作，由用户锁定，用户自行释放
        public bool UserLocked;
        //自动锁，用于粗粒度地防止连续触发，由用户锁定，释放时自动解锁
        public bool AutoLocked;
        //public int ContiniousTapCount;

        public InputState(int timeEachPause)
        {
            PauseRemainingTime = 0;
            TimeEachPause = timeEachPause;
        }

        public void TryHandleOnce(Action<InputState> action)
        {
            TryHandle(action);
            if(Pressed)
                AutoLocked = true;
        }

        public void TryHandle(Action<InputState> action)
        {
            TryHandle<InputState>(action);
        }

        public bool TryHandle<T>(Action<T> action) where T : InputState
        {
            bool res = false;
            //可能还没释放掉按键，就已经再次触发、处理了。因为有时候帧率大于键盘扫描的频率
            if(LastingTimeElapsed > 0)
            {
                PauseRemainingTime--;
                if(!AutoLocked && PauseRemainingTime <= 0)
                {
                    action(this as T);
                    PauseRemainingTime = TimeEachPause;
                    res = true;
                }
                if (Released)
                {
                    HandleRelease();
                }
            }
            return res;
        }

        protected virtual void HandleRelease()
        {
            Released = false;
            AutoLocked = false;
            LastingTimeElapsed = 0;
            PauseRemainingTime = 0;
        }
    }

    public class MouseInputState : InputState
    {
        public ivec2 Position;
        public ivec2 Delta;

        public MouseInputState(int timeEachPause) : base(timeEachPause)
        {

        }
    }

    public static class Input
    {
        internal static bool GameplayEnabled { get; set; }

        internal static void ReleaseGameplay()
        {
            GameplayEnabled = false;
            lastMovementTick = 0;
            GameState.player?.Motor.ResetInput();
            foreach (var state in keyStates.Values.Concat<InputState>(mouseButtonStates.Values))
            {
                state.AutoLocked = state.UserLocked = state.Released = false;
                state.LastingTimeElapsed = state.PauseRemainingTime = 0;
            }
        }
        private static Dictionary<string, GLKeys> keySettings = new Dictionary<string, GLKeys>(128)
        {
            { "LEFT", GLKeys.A },
            { "RIGHT", GLKeys.D },
            { "FRONT", GLKeys.W },
            { "UP", GLKeys.Q },
            { "BACK", GLKeys.S },
            { "DOWN", GLKeys.Z },
            { "JUMP", GLKeys.Space },
            { "FLY", GLKeys.F },
        };

        private static Dictionary<string, GLMouseButtons> mouseSettings = new Dictionary<string, GLMouseButtons>(128)
        {
            { "LEFT", GLMouseButtons.Left },
            { "RIGHT", GLMouseButtons.Right },
            { "WHEEL_SCROLL", GLMouseButtons.Middle },
            { "WHEEL", GLMouseButtons.Middle },
            { "SIDE_FRONT", GLMouseButtons.XButton1 },
            { "SIDE_BACK", GLMouseButtons.XButton2 },
        };

        //public static bool mousePressed;
        //public static float mousePressedTime;

        private static Dictionary<GLKeys, InputState> keyStates = new Dictionary<GLKeys, InputState>(128);
        private static Dictionary<GLMouseButtons, MouseInputState> mouseButtonStates = new Dictionary<GLMouseButtons, MouseInputState>(128);


        static Input()
        {
            foreach (var key in Enum.GetValues(typeof(GLKeys)))
            {
                if (!keyStates.ContainsKey((GLKeys)key))
                    //keyState.Add(key, new KeyState());
                    keyStates.Add((GLKeys)key, new InputState(1));
            }
            foreach (var key in Enum.GetValues(typeof(GLMouseButtons)))
            {
                if (!mouseButtonStates.ContainsKey((GLMouseButtons)key))
                    //keyState.Add(key, new KeyState());
                    mouseButtonStates.Add((GLMouseButtons)key, new MouseInputState(3));
            }
        }

        public static void MouseWheel(GLMouseEventArgs e)
        {
            if (!GameplayEnabled) return;
            var state = GetMouseState(GLMouseButtons.Middle);
            state.LastingTimeElapsed += 1;
            //state.Position = e.Location;
            state.Delta = new ivec2(0, e.Delta);
        }

        public static void MouseDown(GLMouseEventArgs e)
        {
            if (!GameplayEnabled) return;
            var state = GetMouseState(e.Button);
            state.LastingTimeElapsed += 1;
            //state.PauseRemainingTime -= 1;
            state.Position = e.Location;
            //state.Delta = new ivec2(0);
            //mousePressed = true;
        }

        public static void MouseUp(GLMouseEventArgs e)
        {
            if (!GameplayEnabled) return;
            var state = GetMouseState(e.Button);
            //state.LastingTime -= 1;
            state.Released = true;
            state.Position = e.Location;
            //mousePressed = false;
        }

        public static void KeyDown(GLKeyEventArgs e)
        {
            if (!GameplayEnabled) return;
            var state = GetKeyState(e.KeyCode);
            if (state.LastingTimeElapsed == 0 || state.Released)
            {
                if (e.KeyCode == GLKeys.Space)
                    GameState.player.Motor.PressJump(System.Diagnostics.Stopwatch.GetTimestamp() /
                        (double)System.Diagnostics.Stopwatch.Frequency);
                else if (e.KeyCode == GLKeys.F)
                    GameState.player.Motor.ToggleFlight();
            }
            state.Released = false;
            state.LastingTimeElapsed += 1;
            //state.PauseRemainingTime -= 1;
        }

        public static void KeyUp(GLKeyEventArgs e)
        {
            if (!GameplayEnabled) return;
            //keyStates[e.KeyCode].LastingTime = 0;
            var state = GetKeyState(e.KeyCode);
            if (e.KeyCode == GLKeys.Space || e.KeyCode == GLKeys.F || e.KeyCode == GLKeys.W ||
                e.KeyCode == GLKeys.A || e.KeyCode == GLKeys.S || e.KeyCode == GLKeys.D ||
                e.KeyCode == GLKeys.Q || e.KeyCode == GLKeys.Z || IsModifier(e.KeyCode))
            {
                state.LastingTimeElapsed = 0;
                return;
            }
            state.Released = true;
        }

        //public static void KeyDown(string button)
        //{
        //    button = button.ToUpper();
        //    KeyDown(keySettings[button]);
        //}

        //public static void KeyUp(string button)
        //{
        //    button = button.ToUpper();
        //    KeyUp(keySettings[button]);
        //}

        public static InputState GetKeyState(string button)
        {
            button = button.ToUpper();
            return GetKeyState(keySettings[button]);
        }

        public static MouseInputState GetMouseState(string button)
        {
            button = button.ToUpper();
            return GetMouseState(mouseSettings[button]);
        }

        public static InputState GetKeyState(GLKeys enumKey)
        {
            return keyStates[enumKey];
        }

        public static MouseInputState GetMouseState(GLMouseButtons enumButton)
        {
            return mouseButtonStates[enumButton];
        }

        public static void HanleInputs()
        {
            if (!GameplayEnabled) return;
            TryHandleMouseButtons();
            TryHandleMovingButtons();
            TryHandleNumButtons();
            //GetKeyState(GLKeys.C).TryHandle((state) => Commander.TP(GameState.player, new vec3(2, 42, 2)));
        }

        public static void TryHandleMouseButtons()
        {
            foreach (var enumButton in new[] { GLMouseButtons.Left, GLMouseButtons.Right })
            {
                GetMouseState(enumButton).TryHandle<MouseInputState>((state) =>
                {
                    Interact(GameState.raycastResult, enumButton);
                });
            }
            GetMouseState("WHEEL_SCROLL").TryHandle<MouseInputState>((state) =>
            {
                GameState.player.Bag.SelectedIndex += state.Delta.y > 0 ? -1 : 1;
                state.Released = true;
            });
        }

        internal static void Interact(RaycastHit hit, GLMouseButtons button)
        {
            if (hit?.Obj != null && hit.Obj != VoxelBase.None)
                hit.Obj.OnMouseClicked(new MMouseEventArgs { Button = button, Face = hit.Face });
        }

        public static void TryHandleNumButtons()
        {
            for (int i = 0; i < 10; i++)
            {
                int slot = (i + 9) % 10;
                GetKeyState(GLKeys.D0 + i).TryHandleOnce(state => GameState.player.Bag.SelectVisibleSlot(slot));
            }
            GetKeyState(GLKeys.R).TryHandleOnce(state => GameState.player.Bag.CraftSelected());
        }

        private static long lastMovementTick;
        private static bool Held(GLKeys key) => GetKeyState(key).LastingTimeElapsed > 0;

        private static bool IsModifier(GLKeys key) =>
            key == GLKeys.ShiftKey || key == GLKeys.LShiftKey || key == GLKeys.RShiftKey ||
            key == GLKeys.ControlKey || key == GLKeys.LControlKey || key == GLKeys.RControlKey;

        internal static void UpdateMovement()
        {
            if (!GameplayEnabled) return;
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            float elapsed = lastMovementTick == 0 ? 0 :
                (float)((now - lastMovementTick) / (double)System.Diagnostics.Stopwatch.Frequency);
            lastMovementTick = now;
            var forward = GameState.MainCamera.GetFront();
            forward.y = 0;
            forward = forward.normalize();
            var right = forward.cross(new vec3(0, 1, 0));
            int longitudinal = (Held(GLKeys.W) ? 1 : 0) - (Held(GLKeys.S) ? 1 : 0);
            int lateral = (Held(GLKeys.D) ? 1 : 0) - (Held(GLKeys.A) ? 1 : 0);
            bool shift = Held(GLKeys.ShiftKey) || Held(GLKeys.LShiftKey) || Held(GLKeys.RShiftKey);
            bool control = Held(GLKeys.ControlKey) || Held(GLKeys.LControlKey) || Held(GLKeys.RControlKey);
            GameState.player.Motor.Advance(GameState.player, GameState.currWorld,
                forward * longitudinal + right * lateral, control && longitudinal > 0, shift,
                Held(GLKeys.Space) || Held(GLKeys.Q), shift || Held(GLKeys.Z), elapsed);
        }

        public static void TryHandleMovingButtons()
        {

            GetKeyState(GLKeys.X).TryHandleOnce((state) =>
            {
                var pos = GameState.ChosingObj == VoxelBase.None ?
                    GameState.currPosition : GameState.ChosingPosition;
                CompoundCreator.SamplePosition(pos);
            });
            GetKeyState(GLKeys.C).TryHandleOnce((state) => CompoundCreator.CopyVoxels(GameState.currWorld));
            GetKeyState(GLKeys.V).TryHandleOnce((state) =>
            {
                var pos = GameState.currPosition;
                if (GameState.ChosingObj != VoxelBase.None)
                    pos = GameState.ChosingObj.GlobalPosition;
                CompoundCreator.PasteVoxels(GameState.currWorld, pos);
            });
            //GetKeyState(GLKeys.Z).TryHandleOnce((state) => CompoundCreator.SaveCompound(DateTime.Now.ToLongDateString()));
            //GetKeyState(GLKeys.L).TryHandleOnce((state) => CompoundCreator.LoadCompound("tree"));
        }
    }
}
