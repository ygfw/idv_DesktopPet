static class Brand {
#if LUCA_PREVIEW
    public const string Name="卢卡";
    public const string Mutex=@"Local\LucaPreview.Session";
    public const string Folder="LucaPreview";
#else
    public const string Name="桌宠";
    public const string Mutex=@"Local\IdvDesktopPet.Session";
    public const string Folder="IdvDesktopPet";
#endif
}
