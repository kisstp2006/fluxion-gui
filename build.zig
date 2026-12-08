// SPDX-License-Identifier: BSD-2-Clause

const std = @import("std");
const builtin = @import("builtin");

const tests = "UnitTests/RendererCoreTest/Gui/Fluxion.Gui.Tests/Fluxion.Gui.Tests.csproj";

// The library is C# with no native code under it: Zig only hands the projects
// to dotnet, the same steps as the other Fluxion libraries have.
pub fn build(b: *std.Build) void {
    const dotnet = b.option([]const u8, "dotnet", "Path to the .NET SDK's dotnet") orelse "dotnet";

    // zig build test: ids and layout, every widget, windows, popups and
    // menus, tables, text input, settings, docking and the draw lists, with
    // input made up by the tests and no renderer; and the demo window, which
    // must allocate nothing in a frame.
    const run = b.addSystemCommand(&.{ dotnet, "run", "--configuration", "Release", "--project" });
    run.addFileArg(b.path(tests));
    run.addArg("--");
    run.addPassthruArgs();
    run.has_side_effects = true;
    b.step("test", "Run the tests (.NET 10)").dependOn(&run.step);

    // zig build test-aot: the same, compiled ahead of time as the engine is,
    // which also proves nothing in it needs the JIT.
    const publish = b.addSystemCommand(&.{ dotnet, "publish", "--configuration", "Release", "--use-current-runtime", "--property:PublishAot=true" });
    publish.addFileArg(b.path(tests));
    const published = publish.addOutputDirectoryArg2("aot", .{ .prefix = "--output=", .make_absolute = true });
    const run_aot = std.Build.Step.Run.create(b, "run the tests ahead of time");
    run_aot.addFileArg(published.path(b, if (builtin.os.tag == .windows) "Fluxion.Gui.Tests.exe" else "Fluxion.Gui.Tests"));
    run_aot.has_side_effects = true;
    b.step("test-aot", "Run the tests compiled ahead of time (NativeAOT)").dependOn(&run_aot.step);
}
