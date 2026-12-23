using GTA;
using iFruitAddon2;
using LemonUI;
using LemonUI.Menus;
using System;
using System.Windows.Forms;

namespace NavAi
{
    public class Menu
    {
        private readonly ObjectPool pool = new ObjectPool();
        private readonly NativeMenu menu = new NativeMenu("RoutePilot", "GPS Assistant");
        private readonly CustomiFruit phone = new CustomiFruit();
        private ScriptSettings settings = NavigationSettings.Current;
        private Action refresh;
        private bool syncing;
        private Keys menuKey;
        private bool isPressed, openFromPhone;

        public Menu()
        {
            if (!Enum.TryParse(settings.GetValue("Navigation", "Key", "K"), true, out menuKey))
                menuKey = Keys.K;

            var voice = new NativeCheckboxItem("Voice Announcements", settings.GetValue("Navigation", "VoiceAnnouncements", true));
            var volume = new NativeSliderItem("Volume", 100, settings.GetValue("Navigation", "Volume", 20));
            refresh = delegate
            {
                if (!Enum.TryParse(settings.GetValue("Navigation", "Key", "K"), true, out menuKey)) menuKey = Keys.K;
                voice.Checked = settings.GetValue("Navigation", "VoiceAnnouncements", true);
                volume.Value = settings.GetValue("Navigation", "Volume", 20);
            };
            menu.Add(voice);
            menu.Add(volume);
            voice.CheckboxChanged += delegate { Save("VoiceAnnouncements", voice.Checked); };
            volume.ValueChanged += delegate { Save("Volume", volume.Value); };
            AddChoice("Timing", "Turn timing", "When to give the final turn instruction at speed.",
                "Early", "Standard", "Early", "Earlier");
            AddChoice("Tier", "GPS type", "Automatic uses the car's equipment. Premium adds landmark directions when available.",
                "Automatic", "Automatic", "Basic", "Premium");
            pool.Add(menu);

            var contact = new iFruitContact("RoutePilot") { Icon = ContactIcon.ChatIcon };
            contact.Answered += delegate { openFromPhone = true; };
            phone.Contacts.Add(contact);
        }

        private void AddChoice(string key, string title, string description, string fallback, params string[] options)
        {
            int index = Array.IndexOf(options, settings.GetValue("Navigation", key, fallback));
            var item = new NativeListItem<string>(title, description, options);
            item.SelectedIndex = index >= 0 ? index : Array.IndexOf(options, fallback);
            refresh += delegate
            {
                int selected = Array.IndexOf(options, settings.GetValue("Navigation", key, fallback));
                item.SelectedIndex = selected >= 0 ? selected : Array.IndexOf(options, fallback);
            };
            menu.Add(item);
            item.ItemChanged += delegate { Save(key, item.SelectedItem); };
        }

        private void Save<T>(string key, T value)
        {
            if (!syncing) NavigationSettings.Save(key, value);
        }

        public void Process()
        {
            if (settings != NavigationSettings.Current)
            {
                settings = NavigationSettings.Current;
                syncing = true;
                try { refresh(); }
                finally { syncing = false; }
            }
            phone.Update();
            bool pressed = Game.IsKeyPressed(menuKey);
            if (pressed && !isPressed) menu.Visible = !menu.Visible;
            isPressed = pressed;
            pool.Process();
            if (openFromPhone)
            {
                openFromPhone = false;
                phone.Close();
                menu.Visible = true;
            }
        }
    }
}
