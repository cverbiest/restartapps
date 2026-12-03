# The Hyper-V VM that takes the user guide's screenshots when Windows Sandbox is not available.
# Made by New-CaptureVM.ps1, used by ..\Update-Screenshots.ps1.
#
# The account is a throwaway local account inside that VM only: the VM has no shares and is reset to
# its clean checkpoint after every run.
@{
    VmName     = 'DocsCaptureVM'
    Folder     = 'C:\Hyper-V\DocsCaptureVM'
    Checkpoint = 'Clean'
    User       = 'alex'
    Password   = 'Contoso-Demo-1'
    Width      = 1920
    Height     = 1080
}
