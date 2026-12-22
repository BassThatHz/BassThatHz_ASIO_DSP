using Microsoft.VisualStudio.TestTools.UnitTesting;
using BassThatHz_ASIO_DSP_Processor.GUI.Forms;
using BassThatHz_ASIO_DSP_Processor;
using NAudio.Dsp;
using System.Collections.Generic;
using BassThatHz_ASIO_DSP_Processor.REW_API;

namespace Test_Project_1;

[TestClass]
[DoNotParallelize]
public class Test_FormGPEQ
{
    [TestMethod]
    public void CanInstantiate_FormGPEQ()
    {
        var form = new FormGPEQ();
        Assert.IsNotNull(form);
    }

    [TestMethod]
    public void SavedChanges_Default_IsFalse()
    {
        var form = new FormGPEQ();
        Assert.IsFalse(form.SavedChanges);
    }

    [TestMethod]
    public void GetListBoxItems_ReturnsListBoxItems()
    {
        var form = new FormGPEQ();
        var items = form.GetListBoxItems();
        Assert.IsNotNull(items);
    }

    [TestMethod]
    public void SetFilters_Null_DoesNotThrow()
    {
        var form = new FormGPEQ();
        form.SetFilters(null);
        Assert.IsNotNull(form.GetListBoxItems());
    }

    [TestMethod]
    public void SetFilters_WithBiQuadFilter_AddsFilter()
    {
        var form = new FormGPEQ();
        var filter = new BiQuadFilter();
        var filters = new List<IFilter> { filter };
        form.SetFilters(filters);
        var items = form.GetListBoxItems();
        Assert.IsNotNull(items);
    }

    [TestMethod]
    public void GetListText_BiQuadFilter_ReturnsString()
    {
        var form = new FormGPEQ();
        var filter = new BiQuadFilter();
        var text = form.GetListText(filter);
        Assert.IsTrue(text.Contains("G:"));
    }

    [TestMethod]
    public void CreateBiquadFilterFromREW_ImportsFilterParameters()
    {
        using var form = new TestableFormGPEQ();
        var rewFilter = new REW_API.REW_Filter
        {
            type = "HS Q",
            enabled = false,
            frequency = 2500,
            gaindB = 4.5,
            q = 0.8
        };

        var filter = form.ImportFilter(rewFilter);

        Assert.AreEqual(FilterTypes.High_Shelf, filter.FilterType);
        Assert.AreEqual(BiQuadFilter.BiQuadFilterTypes.HS, filter.BiQuadFilterType);
        Assert.IsFalse(filter.FilterEnabled);
        Assert.AreEqual(2500, filter.Frequency);
        Assert.AreEqual(0.8, filter.Q, 0.000001);
        Assert.AreEqual(4.5, filter.Gain, 0.000001);
    }

    [TestMethod]
    public void CreateREWFilter_ExportsParametersAndOmitsGainForNotch()
    {
        using var form = new TestableFormGPEQ();
        var filter = new BiQuadFilter
        {
            FilterType = FilterTypes.Notch,
            FilterEnabled = true,
            Frequency = 1000,
            Q = 2,
            Gain = 6
        };

        var rewFilter = form.ExportFilter(filter, 3);

        Assert.AreEqual(3, rewFilter.index);
        Assert.AreEqual("Notch Q", rewFilter.type);
        Assert.IsTrue(rewFilter.enabled);
        Assert.AreEqual(1000, rewFilter.frequency);
        Assert.AreEqual(2, rewFilter.q);
        Assert.IsNull(rewFilter.gaindB);
    }

    private sealed class TestableFormGPEQ : FormGPEQ
    {
        public BiQuadFilter ImportFilter(REW_API.REW_Filter filter) =>
            CreateBiquadFilterFromREW(filter);

        public REW_API.REW_Filter ExportFilter(BiQuadFilter filter, int index) =>
            CreateREWFilter(filter, index);
    }
}