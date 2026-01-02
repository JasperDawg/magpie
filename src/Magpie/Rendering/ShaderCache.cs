using Auklet.Core;
using System.Runtime.InteropServices;
using Vortice.Vulkan;

namespace Magpie.Rendering;

/// <summary>
/// Represents a cached shader program with vertex and fragment shaders,
/// along with descriptor set layout and pipeline layout.
/// </summary>
public sealed unsafe class ShaderCache : IDisposable {
    private readonly LogicalDevice _device;
    private readonly Dictionary<string, CachedShader> _shaderCache = new();
    private bool _disposed;

    public ShaderCache(LogicalDevice device) {
        _device = device;
    }

    /// <summary>
    /// Gets or creates a cached shader with the specified shaders and descriptor bindings.
    /// </summary>
    /// <param name="key">Unique identifier for this shader configuration.</param>
    /// <param name="vertexShaderCode">Compiled SPIR-V vertex shader bytecode.</param>
    /// <param name="fragmentShaderCode">Compiled SPIR-V fragment shader bytecode.</param>
    /// <param name="descriptorBindings">Descriptor set layout bindings.</param>
    /// <param name="pushConstants">Push constant ranges (optional).</param>
    /// <returns>A cached shader instance.</returns>
    public CachedShader GetOrCreate(
        string key,
        ReadOnlySpan<byte> vertexShaderCode,
        ReadOnlySpan<byte> fragmentShaderCode,
        ReadOnlySpan<DescriptorSetLayoutBinding> descriptorBindings,
        ReadOnlySpan<PushConstant> pushConstants = default) {

        if(_disposed)
            throw new ObjectDisposedException(nameof(ShaderCache));

        if(string.IsNullOrEmpty(key))
            throw new ArgumentException("Key cannot be null or empty.", nameof(key));

        if(_shaderCache.TryGetValue(key, out var cached)) {
            return cached;
        }

        var vertexModule = new ShaderModule(_device, vertexShaderCode.ToArray());
        var fragmentModule = new ShaderModule(_device, fragmentShaderCode.ToArray());

        DescriptorSetLayout descriptorSetLayout = descriptorBindings.IsEmpty
            ? default
            : new DescriptorSetLayout(_device, descriptorBindings);

        PipelineLayout pipelineLayout = new PipelineLayout(
            _device,
            ((VkDescriptorSetLayout)descriptorSetLayout) == VkDescriptorSetLayout.Null ? [] : [descriptorSetLayout],
            pushConstants.IsEmpty ? [] : pushConstants.ToArray()
        );

        var shader = new CachedShader(
            key,
            vertexModule,
            fragmentModule,
            descriptorSetLayout,
            pipelineLayout,
            vertexShaderCode.ToArray(),
            fragmentShaderCode.ToArray()
        );

        _shaderCache[key] = shader;
        return shader;
    }

    /// <summary>
    /// Tries to get a cached shader by key.
    /// </summary>
    public bool TryGet(string key, out CachedShader? shader) {
        if(_disposed)
            throw new ObjectDisposedException(nameof(ShaderCache));

        return _shaderCache.TryGetValue(key, out shader);
    }

    /// <summary>
    /// Removes a shader from the cache and disposes its resources.
    /// </summary>
    public bool Remove(string key) {
        if(_disposed)
            throw new ObjectDisposedException(nameof(ShaderCache));

        if(_shaderCache.TryGetValue(key, out var shader)) {
            _shaderCache.Remove(key);
            shader.Dispose();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Clears all cached shaders and disposes their resources.
    /// </summary>
    public void Clear() {
        if(_disposed)
            throw new ObjectDisposedException(nameof(ShaderCache));

        foreach(var shader in _shaderCache.Values) {
            shader.Dispose();
        }
        _shaderCache.Clear();
    }

    public void Dispose() {
        if(_disposed)
            return;

        Clear();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Represents a cached shader with its associated Vulkan resources.
/// </summary>
public sealed unsafe class CachedShader : IDisposable {
    public string Key { get; }
    public ShaderModule VertexModule { get; private set; }
    public ShaderModule FragmentModule { get; private set; }
    public DescriptorSetLayout DescriptorSetLayout { get; private set; }
    public PipelineLayout PipelineLayout { get; private set; }
    public byte[] VertexShaderCode { get; }
    public byte[] FragmentShaderCode { get; }

    private bool _disposed;

    internal CachedShader(
        string key,
        ShaderModule vertexModule,
        ShaderModule fragmentModule,
        DescriptorSetLayout descriptorSetLayout,
        PipelineLayout pipelineLayout,
        byte[] vertexShaderCode,
        byte[] fragmentShaderCode) {

        Key = key;
        VertexModule = vertexModule;
        FragmentModule = fragmentModule;
        DescriptorSetLayout = descriptorSetLayout;
        PipelineLayout = pipelineLayout;
        VertexShaderCode = vertexShaderCode;
        FragmentShaderCode = fragmentShaderCode;
    }

    public void Dispose() {
        if(_disposed)
            return;

        if(!VertexModule.IsDisposed) {
            VertexModule.Dispose();
        }

        if(!FragmentModule.IsDisposed) {
            FragmentModule.Dispose();
        }

        PipelineLayout.Dispose();
        DescriptorSetLayout.Dispose();

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
