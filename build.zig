// SPDX-License-Identifier: BSD-2-Clause

const std = @import("std");
const builtin = @import("builtin");

const tests = "UnitTests/RendererCoreTest/Gui/Fluxion.Gui.Tests/Fluxion.Gui.Tests.csproj";
const bench = "Tools/Bench/Fluxion.Gui.Bench/Fluxion.Gui.Bench.csproj";
const demo = "Tools/Demo/Fluxion.Gui.Demo/Fluxion.Gui.Demo.csproj";

// The library is C#: Zig fetches Fluxion RHI, Fluxion Shader and Fluxion
// Platform, which the renderer and the platform backend sit on, builds their
// shared libraries, and hands them to dotnet.
pub fn build(b: *std.Build) void {
    const target = b.standardTargetOptions(.{});
    const dotnet = b.option([]const u8, "dotnet", "Path to the .NET SDK's dotnet") orelse "dotnet";

    // zig build test: ids and layout, every widget, windows, popups and
    // menus, tables, text input, navigation, settings, docking and the draw
    // lists, with input made up by the tests; the platform backend fed made up
    // events; the renderer on a device that draws nothing and on Direct3D
    // 11's software rasterizer, read back to the pixel; and the demo window,
    // which must allocate nothing in a frame.
    const test_step = b.step("test", "Run the tests (.NET 10)");
    // zig build test-aot: the same, compiled ahead of time as the engine is,
    // which also proves nothing in it needs the JIT.
    const aot_step = b.step("test-aot", "Run the tests compiled ahead of time (NativeAOT)");
    // zig build bench [-- --out gui.json]: frames of the demo window and of a
    // dense editor-like panel, built, rendered and drawn.
    const bench_step = b.step("bench", "Time frames of the UI, ahead of time");
    // zig build demo: the demo window in a window of its own.
    const demo_step = b.step("demo", "Run the demo window");

    const rhi = b.lazyDependency("fluxion_rhi", .{ .target = target }) orelse return;
    const shader = b.lazyDependency("fluxion_shader", .{ .target = target }) orelse return;
    const platform = b.lazyDependency("fluxion_platform", .{ .target = target }) orelse return;
    const natives: Natives = .{ .rhi = rhi, .shader = shader, .platform = platform };

    const run = dotnetRun(b, dotnet, tests, natives);
    run.addArg("--");
    run.addPassthruArgs();
    test_step.dependOn(&run.step);

    const published = publishAot(b, dotnet, tests, natives);
    const run_aot = std.Build.Step.Run.create(b, "run the tests ahead of time");
    run_aot.addFileArg(published.path(b, exe("Fluxion.Gui.Tests")));
    run_aot.has_side_effects = true;
    aot_step.dependOn(&run_aot.step);

    const bench_published = publishAot(b, dotnet, bench, natives);
    const run_bench = std.Build.Step.Run.create(b, "run the bench");
    run_bench.addFileArg(bench_published.path(b, exe("Fluxion.Gui.Bench")));
    run_bench.addPassthruArgs();
    run_bench.has_side_effects = true;
    bench_step.dependOn(&run_bench.step);

    const run_demo = dotnetRun(b, dotnet, demo, natives);
    run_demo.addArg("--");
    run_demo.addPassthruArgs();
    demo_step.dependOn(&run_demo.step);
}

const Natives = struct {
    rhi: *std.Build.Dependency,
    shader: *std.Build.Dependency,
    platform: *std.Build.Dependency,
};

fn exe(comptime name: []const u8) []const u8 {
    return if (builtin.os.tag == .windows) name ++ ".exe" else name;
}

fn dotnetRun(b: *std.Build, dotnet: []const u8, project: []const u8, natives: Natives) *std.Build.Step.Run {
    const run = b.addSystemCommand(&.{ dotnet, "run", "--configuration", "Release", "--project" });
    run.addFileArg(b.path(project));
    dependencies(run, natives);
    run.has_side_effects = true;
    return run;
}

fn publishAot(b: *std.Build, dotnet: []const u8, project: []const u8, natives: Natives) std.Build.LazyPath {
    const publish = b.addSystemCommand(&.{ dotnet, "publish", "--configuration", "Release", "--use-current-runtime", "--property:PublishAot=true" });
    publish.addFileArg(b.path(project));
    // Zig does not see the C# sources, so dotnet decides what is out of date.
    publish.has_side_effects = true;
    dependencies(publish, natives);
    return publish.addOutputDirectoryArg2("aot", .{ .prefix = "--output=", .make_absolute = true });
}

/// Where the C# projects find Fluxion RHI, Fluxion Shader and Fluxion
/// Platform, and their shared libraries: in the packages Zig fetched and
/// built, not beside this checkout.
fn dependencies(run: *std.Build.Step.Run, natives: Natives) void {
    run.addDirectoryArg2(natives.rhi.path(""), .{ .prefix = "--property:FluxionRhiRoot=", .make_absolute = true });
    run.addDirectoryArg2(natives.shader.path(""), .{ .prefix = "--property:FluxionShaderRoot=", .make_absolute = true });
    run.addDirectoryArg2(natives.platform.path(""), .{ .prefix = "--property:FluxionPlatformRoot=", .make_absolute = true });
    run.addDirectoryArg2(nativeOf(natives.rhi, "fluxion_rhi").getEmittedBin().dirname(), .{ .prefix = "--property:FluxionRhiNativeDir=", .make_absolute = true });
    run.addDirectoryArg2(nativeOf(natives.shader, "fluxion_shader").getEmittedBin().dirname(), .{ .prefix = "--property:FluxionShaderNativeDir=", .make_absolute = true });
    run.addDirectoryArg2(nativeOf(natives.platform, "fluxion_platform").getEmittedBin().dirname(), .{ .prefix = "--property:FluxionPlatformNativeDir=", .make_absolute = true });
}

/// A library a dependency builds for its `native` step.
fn nativeOf(dep: *std.Build.Dependency, name: []const u8) *std.Build.Step.Compile {
    const native = dep.builder.top_level_steps.get("native") orelse @panic("no native step");
    for (native.step.dependencies.items) |step| {
        const install = step.cast(std.Build.Step.InstallArtifact) orelse continue;
        if (std.mem.eql(u8, install.artifact.name, name)) return install.artifact;
    }
    std.debug.panic("no {s} in the native step", .{name});
}
