using System;
using System.Collections;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

public class KeyboardInputSimulator
{
    public void FillForm(ArrayList items)
    {
        SimulateKeyboardInput(items);
    }

    private void SimulateKeyboardInput(ArrayList items)
    {
        for (int i = 0; i < items.Count; i++)
        {
            string currentItem = items[i]?.ToString()?.ToLower() ?? string.Empty;

            switch (currentItem)
            {
                case "tab":
                    SendKeys.SendWait("{TAB}");
                    continue;
                case "enter":
                    SendKeys.SendWait("{ENTER}");
                    continue;
                case "space":
                    SendKeys.SendWait(" ");
                    continue;
                case "comma":
                    SendKeys.SendWait(",");
                    continue;
                default:
                    SendKeys.SendWait(items[i]?.ToString() ?? string.Empty);
                    break;
            }
        }
    }
}
