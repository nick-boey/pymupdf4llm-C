using NUnit.Framework;
using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Core.Tests.Unit;

[TestFixture]
[Category("Unit")]
public class BBoxTests
{
    [Test]
    public void Constructor_CreatesValidBBox()
    {
        var bbox = new BBox(10, 20, 100, 200);

        Assert.That(bbox.X0, Is.EqualTo(10));
        Assert.That(bbox.Y0, Is.EqualTo(20));
        Assert.That(bbox.X1, Is.EqualTo(100));
        Assert.That(bbox.Y1, Is.EqualTo(200));
    }

    [Test]
    public void Width_ReturnsCorrectValue()
    {
        var bbox = new BBox(10, 20, 100, 200);
        Assert.That(bbox.Width, Is.EqualTo(90));
    }

    [Test]
    public void Height_ReturnsCorrectValue()
    {
        var bbox = new BBox(10, 20, 100, 200);
        Assert.That(bbox.Height, Is.EqualTo(180));
    }

    [Test]
    public void IsEmpty_ReturnsTrueForEmptyBBox()
    {
        Assert.That(BBox.Empty.IsEmpty, Is.True);
        Assert.That(new BBox(10, 10, 10, 10).IsEmpty, Is.True);
        Assert.That(new BBox(10, 10, 5, 15).IsEmpty, Is.True);
    }

    [Test]
    public void IsEmpty_ReturnsFalseForValidBBox()
    {
        var bbox = new BBox(10, 20, 100, 200);
        Assert.That(bbox.IsEmpty, Is.False);
    }

    [Test]
    public void Intersect_ReturnsIntersection()
    {
        var bbox1 = new BBox(0, 0, 100, 100);
        var bbox2 = new BBox(50, 50, 150, 150);

        var intersection = bbox1.Intersect(bbox2);

        Assert.That(intersection.X0, Is.EqualTo(50));
        Assert.That(intersection.Y0, Is.EqualTo(50));
        Assert.That(intersection.X1, Is.EqualTo(100));
        Assert.That(intersection.Y1, Is.EqualTo(100));
    }

    [Test]
    public void Intersect_ReturnsEmptyForNonIntersecting()
    {
        var bbox1 = new BBox(0, 0, 50, 50);
        var bbox2 = new BBox(100, 100, 150, 150);

        var intersection = bbox1.Intersect(bbox2);

        Assert.That(intersection.IsEmpty, Is.True);
    }

    [Test]
    public void Union_ReturnsUnion()
    {
        var bbox1 = new BBox(0, 0, 50, 50);
        var bbox2 = new BBox(100, 100, 150, 150);

        var union = bbox1.Union(bbox2);

        Assert.That(union.X0, Is.EqualTo(0));
        Assert.That(union.Y0, Is.EqualTo(0));
        Assert.That(union.X1, Is.EqualTo(150));
        Assert.That(union.Y1, Is.EqualTo(150));
    }

    [Test]
    public void Union_WithEmpty_ReturnsOther()
    {
        var bbox = new BBox(10, 20, 100, 200);

        Assert.That(BBox.Empty.Union(bbox), Is.EqualTo(bbox));
        Assert.That(bbox.Union(BBox.Empty), Is.EqualTo(bbox));
    }

    [Test]
    public void Contains_ReturnsTrueForPointInside()
    {
        var bbox = new BBox(0, 0, 100, 100);

        Assert.That(bbox.Contains(50, 50), Is.True);
        Assert.That(bbox.Contains(0, 0), Is.True);
        Assert.That(bbox.Contains(100, 100), Is.True);
    }

    [Test]
    public void Contains_ReturnsFalseForPointOutside()
    {
        var bbox = new BBox(0, 0, 100, 100);

        Assert.That(bbox.Contains(-1, 50), Is.False);
        Assert.That(bbox.Contains(101, 50), Is.False);
        Assert.That(bbox.Contains(50, -1), Is.False);
        Assert.That(bbox.Contains(50, 101), Is.False);
    }

    [Test]
    public void ToArray_ReturnsCorrectArray()
    {
        var bbox = new BBox(10, 20, 100, 200);
        var array = bbox.ToArray();

        Assert.That(array, Is.EqualTo(new float[] { 10, 20, 100, 200 }));
    }

    [Test]
    public void FromArray_CreatesCorrectBBox()
    {
        var bbox = BBox.FromArray(new float[] { 10, 20, 100, 200 });

        Assert.That(bbox.X0, Is.EqualTo(10));
        Assert.That(bbox.Y0, Is.EqualTo(20));
        Assert.That(bbox.X1, Is.EqualTo(100));
        Assert.That(bbox.Y1, Is.EqualTo(200));
    }

    [Test]
    public void Equality_WorksCorrectly()
    {
        var bbox1 = new BBox(10, 20, 100, 200);
        var bbox2 = new BBox(10, 20, 100, 200);
        var bbox3 = new BBox(10, 20, 101, 200);

        Assert.That(bbox1, Is.EqualTo(bbox2));
        Assert.That(bbox1 == bbox2, Is.True);
        Assert.That(bbox1 != bbox3, Is.True);
    }
}
