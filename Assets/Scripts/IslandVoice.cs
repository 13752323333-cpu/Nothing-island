using System;
using System.Runtime.InteropServices;

// Produce mono PCM on a worker. SAPI never opens a playback device. All speech
// goes through the game's AudioListener, even in a two-player session.
internal static class IslandVoice {
    internal const int Rate=22050;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
    [DllImport("ole32.dll")] static extern int CoInitializeEx(IntPtr reserved,uint flags);
    [DllImport("ole32.dll")] static extern void CoUninitialize();
    [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid cls,IntPtr outer,uint context,ref Guid iid,out IntPtr obj);
    [DllImport("ole32.dll")] static extern int CreateStreamOnHGlobal(IntPtr memory,int deleteOnRelease,out IntPtr stream);

    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct WaveFormat {
        public ushort format,channels;
        public uint rate,bytes;
        public ushort align,bits,extra;
    }
    // Native sapi.h interfaces. Avoid dynamic COM dispatch, which requires
    // desktop .NET automation support absent from Unity's Mono runtime.
    delegate uint Release(IntPtr self);
    delegate int SetId(IntPtr self,IntPtr category,[MarshalAs(UnmanagedType.LPWStr)]string id,int create);
    delegate int SetVoice(IntPtr self,IntPtr token);
    delegate int SetRate(IntPtr self,int speed);
    delegate int SetBaseStream(IntPtr self,IntPtr stream,ref Guid format,ref WaveFormat wave);
    delegate int SetOutput(IntPtr self,IntPtr output,int canChange);
    delegate int Speak(IntPtr self,[MarshalAs(UnmanagedType.LPWStr)]string text,uint flags,IntPtr number);
    delegate int Seek(IntPtr self,long offset,uint origin,out long pos);
    delegate int Read(IntPtr self,IntPtr data,int size,out int count);
    static T Method<T>(IntPtr obj,int index) where T:Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),index*IntPtr.Size));
    static void Drop(IntPtr obj){
        if(obj!=IntPtr.Zero)Method<Release>(obj,2)(obj);
    }
    static void Check(int hr){
        if(hr<0)throw new InvalidOperationException("SAPI 0x"+hr.ToString("X8"));
    }
    static IntPtr Create(string cls,string iid){
        var type=new Guid(cls);var contract=new Guid(iid);
        Check(CoCreateInstance(ref type,IntPtr.Zero,1,ref contract,out var obj));
        return obj;
    }
    static float[] Samples(IntPtr stream){
        var seek=Method<Seek>(stream,5);
        Check(seek(stream,0,2,out long bytes));
        if(bytes<2 || bytes>Rate*2*45 || bytes%2!=0)throw new InvalidOperationException("Invalid narration length.");
        Check(seek(stream,0,0,out _));
        var pcm=new short[bytes/2];
        var buffer=GCHandle.Alloc(pcm,GCHandleType.Pinned);
        try{
            Check(Method<Read>(stream,3)(stream,buffer.AddrOfPinnedObject(),(int)bytes,out int read));
            if(read!=bytes)throw new InvalidOperationException("Incomplete narration.");
        }finally{buffer.Free();}
        var samples=new float[pcm.Length];
        for(int i=0;i<pcm.Length;i++)samples[i]=pcm[i]/32768f;
        return samples;
    }
    internal static float[] Render(string line,int speed=-1){
        int init=CoInitializeEx(IntPtr.Zero,0);
        if(init!=unchecked((int)0x80010106))Check(init); // already in a different COM apartment
        IntPtr voice=IntPtr.Zero,token=IntPtr.Zero,stream=IntPtr.Zero,memory=IntPtr.Zero;
        try{
            voice=Create("96749377-3391-11D2-9EE3-00C04F797396","6C44DF74-72B9-4992-A1EC-EF996E0422D4");
            token=Create("EF411752-3736-4CB4-9C8C-8EF4CCB58EFE","14056589-E16C-11D2-BB90-00C04F8EE6C0");
            const string huihui=@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech\Voices\Tokens\TTS_MS_ZH-CN_HUIHUI_11.0";
            Check(Method<SetId>(token,15)(token,IntPtr.Zero,huihui,0));
            Check(Method<SetVoice>(voice,18)(voice,token));
            Check(Method<SetRate>(voice,28)(voice,speed));
            Check(CreateStreamOnHGlobal(IntPtr.Zero,1,out memory));
            stream=Create("715D9C59-4442-11D2-9605-00C04F8EE628","12E3CCA9-7518-44C5-A5E7-BA5A79CB929E");
            var format=new Guid("C31ADBAE-527F-4FF5-A230-F62BB61FF70C");
            var wave=new WaveFormat {format=1,channels=1,rate=Rate,bytes=Rate*2,align=2,bits=16};
            Check(Method<SetBaseStream>(stream,15)(stream,memory,ref format,ref wave));
            Check(Method<SetOutput>(voice,13)(voice,stream,0));
            Check(Method<Speak>(voice,20)(voice,line,16,IntPtr.Zero)); // synchronous, plain text
            return Samples(memory);
        }finally{
            Drop(voice);Drop(token);Drop(stream);Drop(memory);
            if(init>=0)CoUninitialize();
        }
    }
#else
    internal static float[] Render(string line,int speed=-1)=>null;
#endif
}
