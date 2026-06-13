namespace FitX.Client.Services;

/// <summary>
/// Tiny scoped service that lets the Navbar's hamburger button and the Sidebar
/// share a "is open" flag without coupling them directly. Mobile only —
/// on desktop the sidebar is always rendered next to content.
/// </summary>
public class SidebarState
{
    public bool IsOpen { get; private set; }
    public event Action? OnChange;

    public void Toggle() { IsOpen = !IsOpen; OnChange?.Invoke(); }
    public void Open()   { if (!IsOpen) { IsOpen = true;  OnChange?.Invoke(); } }
    public void Close()  { if (IsOpen)  { IsOpen = false; OnChange?.Invoke(); } }
}
