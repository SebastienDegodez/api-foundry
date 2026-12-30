using Acme.Payments.V1;
using Google.Protobuf;
using Google.Protobuf.Reflection;

namespace Foundry.UnitTest.GrpcMethods;

/// <summary>The files of the service of the scenarios, and what <c>protoc</c> made of them, as Microcks keeps both: no comment in the descriptor.</summary>
internal static class ProtoFiles
{
    internal const string Money = "acme/common/v1/money.proto";
    internal const string Refund = "acme/payments/v1/refund.proto";

    internal static string Text(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "GrpcMethods", "Protos", name));

    /// <summary>The descriptor of the file of the service and of all it imports, each after those it imports.</summary>
    internal static FileDescriptorSet Compiled() => Compiled(RefundReflection.Descriptor);

    /// <summary>The descriptor of this file and of all it imports.</summary>
    internal static FileDescriptorSet Compiled(FileDescriptor served)
    {
        var files = new List<FileDescriptor>();
        Add(served, files);
        return new FileDescriptorSet { File = { files.Select(file => file.ToProto()) } };
    }

    internal static string InBase64(FileDescriptorSet descriptor) => descriptor.ToByteString().ToBase64();

    private static void Add(FileDescriptor file, List<FileDescriptor> files)
    {
        foreach (var imported in file.Dependencies.Where(imported => !files.Contains(imported)))
        {
            Add(imported, files);
        }

        files.Add(file);
    }
}
