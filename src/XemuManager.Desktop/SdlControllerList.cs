using System.Text;
using SDL;
using XemuManager.Core.Platform;

namespace XemuManager.Desktop;

/// <summary>
/// لیست دسته‌های وصل‌شده. xemu برای هر پورت شناسه SDL دسته رو ذخیره می‌کنه،
/// پس از همون SDL استفاده می‌کنیم تا شناسه دقیقاً یکی باشه.
/// </summary>
/// <remarks>
/// SDL باید روی همون رشته‌ای که راه‌اندازیش کرده زنده بمونه، وگرنه دسته‌ها رو پیدا نمی‌کنه
/// (و چند لحظه هم طول می‌کشه تا اولین دسته دیده بشه). برای همین یک رشته مخصوص داره
/// که لیست رو هر نیم ثانیه تازه می‌کنه؛ <see cref="Connected"/> فقط آخرین لیست رو برمی‌گردونه.
/// </remarks>
public sealed unsafe class SdlControllerList : IControllerList
{
    private const int RefreshMs = 500;
    private const int FirstListMs = 1500;

    private readonly ManualResetEventSlim _first = new();
    private readonly object _start = new();
    private volatile IReadOnlyList<ControllerInfo> _latest = [];
    private bool _started;

    public IReadOnlyList<ControllerInfo> Connected()
    {
        lock (_start)
        {
            if (!_started)
            {
                _started = true;
                new Thread(Watch) { IsBackground = true, Name = "Controllers" }.Start();
            }
        }

        // فقط بار اول ممکنه کمی صبر کنه
        _first.Wait(FirstListMs);
        return _latest;
    }

    private void Watch()
    {
        try
        {
            // ویندوز دسته بلوتوثی رو فقط به پنجره فعال نشون می‌ده؛ مثل خود xemu پس‌زمینه هم قبول می‌کنیم
            SDL3.SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");

            if (!SDL3.SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_GAMEPAD))
                return;

            // دسته‌ای که چند لحظه بعد از شروع دیده می‌شه هم توی لیست بیاد
            var attempts = 0;
            while (true)
            {
                SDL3.SDL_UpdateGamepads();
                _latest = Read();
                if (_latest.Count > 0 || ++attempts >= 3)
                    _first.Set();

                Thread.Sleep(RefreshMs);
            }
        }
        catch (Exception)
        {
            // SDL بالا نیومد؛ فقط کیبورد و هیچی می‌مونه
        }
        finally
        {
            _first.Set();
        }
    }

    private static IReadOnlyList<ControllerInfo> Read()
    {
        int count;
        var ids = SDL3.SDL_GetGamepads(&count);
        if (ids is null)
            return [];

        var result = new List<ControllerInfo>();
        for (var i = 0; i < count; i++)
        {
            var name = SDL3.SDL_GetGamepadNameForID(ids[i]) ?? "Controller";
            result.Add(new ControllerInfo(name, GuidOf(ids[i])));
        }

        SDL3.SDL_free(ids);
        return result;
    }

    private static string GuidOf(SDL_JoystickID id)
    {
        var buffer = new byte[40];
        fixed (byte* text = buffer)
            SDL3.SDL_GUIDToString(SDL3.SDL_GetJoystickGUIDForID(id), text, buffer.Length);
        return Encoding.ASCII.GetString(buffer).TrimEnd('\0');
    }
}
