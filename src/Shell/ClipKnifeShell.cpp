#include <windows.h>
#include <shobjidl.h>
#include <shlwapi.h>
#include <string>
#include <new>

static long objects;
static const wchar_t* Settings = L"Software\\ClipKnife\\ShellMenu";

struct Verb
{
    CLSID id;
    const wchar_t* name;
    const wchar_t* tool;
};

static const Verb verbs[] =
{
    { { 0x9D75D5C3, 0x2B61, 0x48A2, { 0xA7, 0x19, 0x12, 0xAC, 0x88, 0xAB, 0xE9, 0xD1 } }, L"Compress", L"compress" },
    { { 0x723FBE2B, 0xDAB3, 0x40F8, { 0xA4, 0x1D, 0x0C, 0xD6, 0xCE, 0x60, 0x36, 0xFB } }, L"Convert", L"convert" },
    { { 0x7090B38C, 0x072D, 0x4D1F, { 0x9B, 0xCF, 0x92, 0x06, 0x80, 0xC1, 0xE0, 0x1F } }, L"Audio", L"audio" }
};

static std::wstring ReadText(const std::wstring& name)
{
    wchar_t buffer[2048];
    DWORD size = sizeof(buffer);
    if (RegGetValueW(HKEY_CURRENT_USER, Settings, name.c_str(), RRF_RT_REG_SZ, NULL, buffer, &size) != ERROR_SUCCESS) return std::wstring();
    return std::wstring(buffer);
}

static bool Enabled(const wchar_t* name)
{
    DWORD value = 0, size = sizeof(value);
    return RegGetValueW(HKEY_CURRENT_USER, Settings, name, RRF_RT_REG_DWORD, NULL, &value, &size) == ERROR_SUCCESS && value != 0;
}

static std::wstring Application()
{
    std::wstring exe = ReadText(L"Exe");
    if (exe.empty() || GetFileAttributesW(exe.c_str()) == INVALID_FILE_ATTRIBUTES) return std::wstring();
    return exe;
}

class Command : public IExplorerCommand
{
    long references;
    const Verb& verb;

public:
    Command(const Verb& v) : references(1), verb(v) { InterlockedIncrement(&objects); }
    virtual ~Command() { InterlockedDecrement(&objects); }

    IFACEMETHODIMP QueryInterface(REFIID riid, void** result)
    {
        if (riid == IID_IUnknown || riid == IID_IExplorerCommand)
        {
            *result = static_cast<IExplorerCommand*>(this);
            AddRef();
            return S_OK;
        }
        *result = NULL;
        return E_NOINTERFACE;
    }

    IFACEMETHODIMP_(ULONG) AddRef() { return InterlockedIncrement(&references); }

    IFACEMETHODIMP_(ULONG) Release()
    {
        long left = InterlockedDecrement(&references);
        if (left == 0) delete this;
        return left;
    }

    IFACEMETHODIMP GetTitle(IShellItemArray*, LPWSTR* title)
    {
        std::wstring text = ReadText(std::wstring(verb.name) + L".Label");
        if (text.empty()) text = std::wstring(L"ClipKnife: ") + verb.name;
        return SHStrDupW(text.c_str(), title);
    }

    IFACEMETHODIMP GetIcon(IShellItemArray*, LPWSTR* icon)
    {
        *icon = NULL;
        std::wstring exe = Application();
        if (exe.empty()) return E_NOTIMPL;
        return SHStrDupW((L"\"" + exe + L"\",0").c_str(), icon);
    }

    IFACEMETHODIMP GetToolTip(IShellItemArray*, LPWSTR* tip) { *tip = NULL; return E_NOTIMPL; }

    IFACEMETHODIMP GetCanonicalName(GUID* name) { *name = verb.id; return S_OK; }

    IFACEMETHODIMP GetState(IShellItemArray*, BOOL, EXPCMDSTATE* state)
    {
        *state = Enabled(verb.name) && !Application().empty() ? ECS_ENABLED : ECS_HIDDEN;
        return S_OK;
    }

    IFACEMETHODIMP Invoke(IShellItemArray* items, IBindCtx*)
    {
        std::wstring exe = Application();
        if (exe.empty() || items == NULL) return E_FAIL;
        DWORD count = 0;
        HRESULT hr = items->GetCount(&count);
        if (FAILED(hr)) return hr;
        if (count > 15) count = 15;
        for (DWORD i = 0; i < count; i++)
        {
            IShellItem* item = NULL;
            if (FAILED(items->GetItemAt(i, &item))) continue;
            LPWSTR path = NULL;
            if (SUCCEEDED(item->GetDisplayName(SIGDN_FILESYSPATH, &path)))
            {
                hr = Start(exe, path);
                CoTaskMemFree(path);
            }
            item->Release();
        }
        return hr;
    }

    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* flags) { *flags = ECF_DEFAULT; return S_OK; }

    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** list) { *list = NULL; return E_NOTIMPL; }

private:
    HRESULT Start(const std::wstring& exe, const wchar_t* path)
    {
        std::wstring line = L"\"" + exe + L"\" \"" + path + L"\" --tool " + verb.tool;
        STARTUPINFOW startup = { sizeof(startup) };
        PROCESS_INFORMATION process = {};
        std::wstring folder = exe.substr(0, exe.find_last_of(L'\\'));
        if (!CreateProcessW(exe.c_str(), &line[0], NULL, NULL, FALSE, 0, NULL, folder.c_str(), &startup, &process))
            return HRESULT_FROM_WIN32(GetLastError());
        AllowSetForegroundWindow(process.dwProcessId);
        CloseHandle(process.hThread);
        CloseHandle(process.hProcess);
        return S_OK;
    }
};

class Factory : public IClassFactory
{
    long references;
    const Verb& verb;

public:
    Factory(const Verb& v) : references(1), verb(v) { InterlockedIncrement(&objects); }
    virtual ~Factory() { InterlockedDecrement(&objects); }

    IFACEMETHODIMP QueryInterface(REFIID riid, void** result)
    {
        if (riid == IID_IUnknown || riid == IID_IClassFactory)
        {
            *result = static_cast<IClassFactory*>(this);
            AddRef();
            return S_OK;
        }
        *result = NULL;
        return E_NOINTERFACE;
    }

    IFACEMETHODIMP_(ULONG) AddRef() { return InterlockedIncrement(&references); }

    IFACEMETHODIMP_(ULONG) Release()
    {
        long left = InterlockedDecrement(&references);
        if (left == 0) delete this;
        return left;
    }

    IFACEMETHODIMP CreateInstance(IUnknown* outer, REFIID riid, void** result)
    {
        *result = NULL;
        if (outer != NULL) return CLASS_E_NOAGGREGATION;
        Command* command = new (std::nothrow) Command(verb);
        if (command == NULL) return E_OUTOFMEMORY;
        HRESULT hr = command->QueryInterface(riid, result);
        command->Release();
        return hr;
    }

    IFACEMETHODIMP LockServer(BOOL lock)
    {
        if (lock) InterlockedIncrement(&objects);
        else InterlockedDecrement(&objects);
        return S_OK;
    }
};

BOOL WINAPI DllMain(HINSTANCE instance, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
    {
        DisableThreadLibraryCalls(instance);
    }
    return TRUE;
}

STDAPI DllGetClassObject(REFCLSID id, REFIID riid, LPVOID* result)
{
    *result = NULL;
    for (const Verb& verb : verbs)
    {
        if (id != verb.id) continue;
        Factory* factory = new (std::nothrow) Factory(verb);
        if (factory == NULL) return E_OUTOFMEMORY;
        HRESULT hr = factory->QueryInterface(riid, result);
        factory->Release();
        return hr;
    }
    return CLASS_E_CLASSNOTAVAILABLE;
}

STDAPI DllCanUnloadNow()
{
    return objects == 0 ? S_OK : S_FALSE;
}
