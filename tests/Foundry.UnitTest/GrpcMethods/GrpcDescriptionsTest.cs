using System.Diagnostics;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Kind = Google.Protobuf.Reflection.FieldDescriptorProto.Types.Type;
using Times = Google.Protobuf.Reflection.FieldDescriptorProto.Types.Label;

namespace Foundry.UnitTest.GrpcMethods;

/// <summary>What the reader keeps of the contract of a gRPC service, and those it refuses, each quickly.</summary>
public sealed class GrpcDescriptionsTest
{
    private const string Service = "acme.v1.Things";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Fact]
    public void The_types_no_method_leads_to_are_left_out_and_each_other_is_described_once()
    {
        var read = Read(File(Message("Asked", Of("B", 1, ".acme.v1.B")), Message("Given", Of("B", 1, ".acme.v1.B")), Message("B", Of("again", 1, ".acme.v1.B")), Message("Lost")));

        Assert.Equal([".acme.v1.Asked", ".acme.v1.Given", ".acme.v1.B"], read.Messages.Select(message => message.Name));
        Assert.Equal(new DescribedGrpcMethod("Get", new(".acme.v1.Asked", false), new(".acme.v1.Given", true)), read.Methods.Single());
        Assert.Empty(read.MissingFiles);
        Assert.Empty(read.Imports);
        Assert.Equal(DescribedGrpcWords.None, read.Words);
    }

    [Theory]
    [InlineData(Kind.Double, "double")]
    [InlineData(Kind.Float, "float")]
    [InlineData(Kind.Int64, "int64")]
    [InlineData(Kind.Uint64, "uint64")]
    [InlineData(Kind.Int32, "int32")]
    [InlineData(Kind.Fixed64, "fixed64")]
    [InlineData(Kind.Fixed32, "fixed32")]
    [InlineData(Kind.Bool, "bool")]
    [InlineData(Kind.String, "string")]
    [InlineData(Kind.Bytes, "bytes")]
    [InlineData(Kind.Uint32, "uint32")]
    [InlineData(Kind.Sfixed32, "sfixed32")]
    [InlineData(Kind.Sfixed64, "sfixed64")]
    [InlineData(Kind.Sint32, "sint32")]
    [InlineData(Kind.Sint64, "sint64")]
    public void A_scalar_is_named_as_a_file_writes_it(Kind type, string name)
    {
        var read = Read(File(Message("Asked", new FieldDescriptorProto { Name = "x", Number = 7, Type = type }), Message("Given")));

        Assert.Equal(new DescribedGrpcField("x", 7, name, DescribedGrpcLabel.Singular), read.Messages[0].Fields.Single());
    }

    [Fact]
    public void How_many_times_a_field_is_given_is_read_of_its_label_its_choice_and_its_map()
    {
        var asked = Message(
            "Asked",
            new() { Name = "many", Number = 1, Type = Kind.String, Label = Times.Repeated },
            new() { Name = "maybe", Number = 2, Type = Kind.String, OneofIndex = 1, Proto3Optional = true },
            new() { Name = "one", Number = 3, Type = Kind.String, OneofIndex = 0 },
            new() { Name = "outside", Number = 4, Type = Kind.String, OneofIndex = 9 },
            new() { Name = "table", Number = 5, Type = Kind.Message, Label = Times.Repeated, TypeName = ".acme.v1.Asked.TableEntry" },
            new() { Name = "nested", Number = 6, Type = Kind.Message, Label = Times.Repeated, TypeName = ".acme.v1.Asked.Nested" });
        asked.OneofDecl.Add([new OneofDescriptorProto { Name = "choice" }, new OneofDescriptorProto { Name = "_maybe" }]);
        asked.NestedType.Add(Message("Nested", Text("a", 1), Text("b", 2)));
        var entry = Message("TableEntry", new() { Name = "key", Number = 1, Type = Kind.Int32 }, Of("value", 2, ".acme.v1.Given"));
        entry.Options = new MessageOptions { MapEntry = true };
        asked.NestedType.Add(entry);

        var read = Read(File(asked, Message("Given")));

        Assert.Equal(
            [
                ("many", "string", DescribedGrpcLabel.Repeated, null), ("maybe", "string", DescribedGrpcLabel.Optional, null), ("one", "string", DescribedGrpcLabel.OneOf, "choice"),
                ("outside", "string", DescribedGrpcLabel.Singular, null), ("table", ".acme.v1.Given", DescribedGrpcLabel.Map, "int32"), ("nested", ".acme.v1.Asked.Nested", DescribedGrpcLabel.Repeated, null),
            ],
            read.Messages[0].Fields.Select(field => (field.Name, field.Type, field.Label, field.Of)));
        Assert.DoesNotContain(read.Messages, message => message.Name.EndsWith("Entry", StringComparison.Ordinal));
    }

    [Fact]
    public void A_message_of_proto2_a_file_imports_says_what_it_requires()
    {
        var old = new FileDescriptorProto { Name = "old.proto", Package = "old" };
        old.MessageType.Add(Message("Old", new FieldDescriptorProto { Name = "must", Number = 1, Type = Kind.String, Label = Times.Required }, new FieldDescriptorProto { Name = "may", Number = 2, Type = Kind.String, Label = Times.Optional }));
        var file = File(Message("Asked", Of("old", 1, ".old.Old")), Message("Given"));
        file.Dependency.Add(["old.proto", "lost.proto", "google/protobuf/any.proto"]);

        var read = Read(file, old);

        Assert.Equal([DescribedGrpcLabel.Required, DescribedGrpcLabel.Optional], read.Messages.Single(message => message.Name == ".old.Old").Fields.Select(field => field.Label));
        Assert.Equal(["old.proto", "lost.proto"], read.Imports);
        Assert.Equal(["lost.proto"], read.MissingFiles);
    }

    [Fact]
    public void The_files_imported_by_those_imported_are_named_too_each_once_even_when_they_import_one_another()
    {
        var file = File(Message("Asked"), Message("Given"));
        file.Dependency.Add(["a.proto", "b.proto"]);

        var read = Read(
            file,
            Importing("a.proto", "c.proto", "google/protobuf/any.proto"),
            Importing("b.proto", "c.proto", "a.proto"),
            Importing("c.proto", "a.proto", "things.proto", "lost.proto"),
            Importing("google/protobuf/any.proto", "beyond.proto"),
            Importing("other.proto", "elsewhere.proto"));

        Assert.Equal(["a.proto", "b.proto", "c.proto", "lost.proto"], read.Imports);
    }

    [Fact]
    public void A_contract_that_imports_more_files_than_a_page_could_list_is_refused()
    {
        var file = File(Message("Asked"), Message("Given"));
        file.Dependency.Add("a.proto");
        var imported = Importing("a.proto", [.. Enumerable.Range(0, 999).Select(rank => $"{rank}.proto")]);
        Assert.Equal(1_000, Read(file, imported).Imports.Count);

        imported.Dependency.Add("more.proto");

        Assert.Equal(ContractNotReadableReason.TooLarge, Refused(Source(file, imported)));
    }

    [Fact]
    public void The_numbers_reserved_are_written_as_the_file_does_and_what_is_deprecated_is_said()
    {
        var asked = Message("Asked", new FieldDescriptorProto { Name = "x", Number = 1, Type = Kind.Enum, TypeName = ".acme.v1.E", Options = new FieldOptions { Deprecated = true } });
        asked.Options = new MessageOptions { Deprecated = true };
        asked.ReservedRange.Add([Range(2, 3), Range(4, 7), Range(100, 536_870_912)]);
        asked.ReservedName.Add("old");
        var file = File(asked, Message("Given"));
        file.EnumType.Add(new EnumDescriptorProto { Name = "E", Options = new EnumOptions { Deprecated = true }, Value = { new EnumValueDescriptorProto { Name = "ONE", Number = -1, Options = new EnumValueOptions { Deprecated = true } } } });
        file.Service[0].Options = new ServiceOptions { Deprecated = true };
        file.Service[0].Method[0].Options = new MethodOptions { Deprecated = true };

        var read = Read(file);

        Assert.Equal(["2", "4 to 6", "100 to max", "old"], read.Messages[0].Reserved);
        Assert.True(read.Words.Deprecated && read.Methods[0].Words.Deprecated && read.Messages[0].Words.Deprecated && read.Messages[0].Fields[0].Words.Deprecated);
        Assert.False(read.Messages[1].Words.Deprecated);
        var enumeration = Assert.Single(read.Enumerations);
        Assert.Equal((".acme.v1.E", true, "ONE", -1, true), (enumeration.Name, enumeration.Words.Deprecated, enumeration.Values[0].Name, enumeration.Values[0].Number, enumeration.Values[0].Words.Deprecated));
    }

    [Fact]
    public void The_types_of_a_file_without_package_are_named_after_a_dot_with_their_comments()
    {
        var file = File(Message("Asked", Text("x", 1)), Message("Given"));
        (file.Package, file.Service[0].Method[0].InputType, file.Service[0].Method[0].OutputType) = (string.Empty, ".Asked", ".Given");

        var read = new GrpcDescriptions().Service(new("Things", ProtoFiles.InBase64(new FileDescriptorSet { File = { file } }), ["// Demandé\nmessage Asked {\n  // Un texte\n  string x = 1;\n}\n// Les choses\nservice Things {\n  // Lit\n  rpc Get (Asked) returns (Given);\n}"]));

        Assert.Equal(("Les choses", "Lit", "Demandé", "Un texte"), (read.Words.Description, read.Methods[0].Words.Description, read.Messages[0].Words.Description, read.Messages[0].Fields[0].Words.Description));
        Assert.Equal([".Asked", ".Given"], read.Messages.Select(message => message.Name));
    }

    [Theory]
    [InlineData("pas du base 64")]
    [InlineData("bm9uZQ==")]
    [InlineData("")]
    public void A_descriptor_no_one_can_read_is_refused(string descriptor) => Assert.Equal(ContractNotReadableReason.NotOpenApi, Refused(new(Service, descriptor, [])));

    [Fact]
    public void A_name_no_page_could_show_is_refused_wherever_it_is()
    {
        var name = new string('a', 501);
        Assert.All(
            new Action<FileDescriptorProto>[]
            {
                file => file.MessageType[0].Name = name,
                file => file.MessageType[0].Field[0].Name = name,
                file => file.MessageType[0].Field[0].TypeName = name,
                file => file.MessageType[0].ReservedName.Add(name),
                file => file.Service[0].Method[0].Name = name,
                file => file.Service[0].Method[0].InputType = name,
                file => file.Service[0].Method[0].OutputType = name,
                file => file.Dependency.Add(name),
            },
            change =>
            {
                var file = File(Message("Asked", Text("x", 1)), Message("Given"));
                change(file);
                Assert.Equal(ContractNotReadableReason.TooLarge, Refused(Source(file)));
            });
    }

    [Fact]
    public void A_contract_beyond_the_bounds_is_refused_quickly()
    {
        var watch = Stopwatch.StartNew();
        var types = File(Message("Asked"), Message("Given"));
        types.MessageType.Add(Enumerable.Range(0, 19_998).Select(rank => Message("M" + rank)));
        Assert.Equal(2, Read(types).Messages.Count);
        types.EnumType.Add(new EnumDescriptorProto { Name = "One" });

        Assert.Equal(ContractNotReadableReason.TooLarge, Refused(Source(types)));
        Assert.Equal(ContractNotReadableReason.TooLarge, Refused(new(Service, new string('A', 1_398_105), [])));
        Assert.Equal(ContractNotReadableReason.TooLarge, Refused(new(Service, string.Empty, [new string(' ', 2_000_000), new string(' ', 1_145_729)])));
        // One mebibyte of messages without anything, the costliest bytes there are, and no service.
        Assert.Equal(ContractNotReadableReason.NotOpenApi, Refused(new(Service, Convert.ToBase64String(Emptied(524_000)), [])));
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Patience);
    }

    private static byte[] Emptied(int messages)
    {
        var file = new byte[messages * 2];
        Enumerable.Range(0, messages).ToList().ForEach(rank => file[rank * 2] = 0x22);
        return [0x0A, .. LengthOf(file.Length), .. file];
    }

    private static byte[] LengthOf(int length)
    {
        using var written = new MemoryStream();
        using (var output = new CodedOutputStream(written, leaveOpen: true))
        {
            output.WriteLength(length);
        }

        return written.ToArray();
    }

    private static ContractNotReadableReason Refused(GrpcContractSource source)
    {
        Assert.Null(new ContractGrpcDescriptions(new GrpcDescriptions()).Service(source));
        return Assert.Throws<ContractNotReadableException>(() => new GrpcDescriptions().Service(source)).Reason;
    }

    private static ContractGrpc Read(params FileDescriptorProto[] files) => new GrpcDescriptions().Service(Source(files));

    private static GrpcContractSource Source(params FileDescriptorProto[] files) => new(Service, ProtoFiles.InBase64(new FileDescriptorSet { File = { files } }), []);

    /// <summary>A file whose service takes the message <c>Asked</c> and gives a stream of <c>Given</c>.</summary>
    private static FileDescriptorProto File(params DescriptorProto[] messages) => new()
    {
        Name = "things.proto",
        Package = "acme.v1",
        Syntax = "proto3",
        MessageType = { messages },
        Service = { new ServiceDescriptorProto { Name = "Things", Method = { new MethodDescriptorProto { Name = "Get", InputType = ".acme.v1.Asked", OutputType = ".acme.v1.Given", ServerStreaming = true } } } },
    };

    private static FileDescriptorProto Importing(string name, params string[] imported) => new() { Name = name, Syntax = "proto3", Dependency = { imported } };

    private static DescriptorProto Message(string name, params FieldDescriptorProto[] fields) => new() { Name = name, Field = { fields } };

    private static FieldDescriptorProto Text(string name, int number) => new() { Name = name, Number = number, Type = Kind.String };

    private static FieldDescriptorProto Of(string name, int number, string type) => new() { Name = name, Number = number, Type = Kind.Message, TypeName = type };

    private static DescriptorProto.Types.ReservedRange Range(int start, int end) => new() { Start = start, End = end };
}
