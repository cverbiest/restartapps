namespace DevWorkspaceLauncher.Tests;

public class SshCopyIdTests
{
    private const string Home = @"C:\Users\alex";
    private const string Key = "ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIExampleKeyOnly alex@dev-host-01";

    [Fact]
    public void Uses_the_hosts_identity_file_with_pub_added()
    {
        var expected = Path.Combine(Home, ".ssh/id_dev") + ".pub";

        Assert.Equal(expected, SshCopyId.FindPublicKey("~/.ssh/id_dev", Home, path => path == expected));
        Assert.Null(SshCopyId.FindPublicKey("~/.ssh/id_dev", Home, _ => false));
    }

    [Fact]
    public void Without_an_identity_file_takes_the_first_default_key_there()
    {
        var rsa = Path.Combine(Home, ".ssh", "id_rsa.pub");
        var ed25519 = Path.Combine(Home, ".ssh", "id_ed25519.pub");

        Assert.Equal(rsa, SshCopyId.FindPublicKey(null, Home, path => path == rsa));
        Assert.Equal(ed25519, SshCopyId.FindPublicKey("", Home, path => path == rsa || path == ed25519));
        Assert.Null(SshCopyId.FindPublicKey(null, Home, _ => false));
    }

    [Fact]
    public void Reads_the_key_line_and_drops_unsafe_comment_characters()
    {
        Assert.Equal(Key, SshCopyId.ReadPublicKey(Key + "\r\n"));
        Assert.Equal("ssh-rsa AAAAB3Nza== alexs laptop", SshCopyId.ReadPublicKey("ssh-rsa AAAAB3Nza== alex's \"laptop\"%"));
        Assert.Equal("ecdsa-sha2-nistp256 AAAAE2Vj", SshCopyId.ReadPublicKey("ecdsa-sha2-nistp256 AAAAE2Vj"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("-----BEGIN OPENSSH PRIVATE KEY-----\nb3BlbnNzaC1rZXk=")]
    [InlineData("ssh-ed25519 not'base64")]
    public void Refuses_what_is_not_a_public_key(string text) => Assert.Null(SshCopyId.ReadPublicKey(text));

    [Fact]
    public void The_remote_command_adds_the_key_once_and_has_no_double_quotes()
    {
        var command = SshCopyId.RemoteCommand(Key);

        Assert.Contains($"grep -qxF '{Key}' ~/.ssh/authorized_keys", command);
        Assert.Contains($"echo '{Key}' >> ~/.ssh/authorized_keys", command);
        Assert.StartsWith("umask 077;", command);
        Assert.DoesNotContain('"', command);
    }

    [Fact]
    public void The_console_runs_ssh_on_the_alias_and_pauses_on_failure()
    {
        var arguments = SshCopyId.ConsoleArguments("dev03", Key);

        Assert.Contains($"ssh.exe dev03 \"{SshCopyId.RemoteCommand(Key)}\"", arguments);
        Assert.Contains("if errorlevel 1 (", arguments);
        Assert.Contains("pause", arguments);
    }
}
