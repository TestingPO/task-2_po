using Moq;
using NUnit.Framework;
using nunittest1;

namespace BehaviorChecks;

public sealed class OpenGuard : ClassUnderTest
{
    public OpenGuard(IAffectingClass dependency) : base(dependency)
    {
    }

    public int ReadThroughGuard(int arg) => ProtectedMethod(arg);
}

[TestFixture]
public class CeilingChecks
{
    [TestCase(23, 11, 23)]
    [TestCase(4, 19, 19)]
    [TestCase(8, 8, 8)]
    public void LargerOfStoredAndPassed_IsReturned(int stored, int passed, int expected)
    {
        var dependency = new Mock<IAffectingClass>();
        dependency.SetupGet(item => item.Val).Returns(stored);
        var subject = new ClassUnderTest(dependency.Object);

        var actual = subject.PublicMethod(passed);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [TestCase(13, 44)]
    [TestCase(27, 6)]
    public void PlainNeighbor_ReturnsItsOwnResult(int stored, int passed)
    {
        var dependency = new Mock<IAffectingClass>();
        dependency.SetupGet(item => item.Val).Returns(stored);
        var subject = new ClassUnderTest2(new AffectingClass { Val = stored });

        var fromNeighbor = subject.CallAffectingMethod();
        var fromCeiling = new ClassUnderTest(dependency.Object).PublicMethod(passed);

        Assert.Multiple(() =>
        {
            Assert.That(fromNeighbor, Is.EqualTo(1));
            Assert.That(fromCeiling, Is.EqualTo(Math.Max(stored, passed)));
        });
    }
}

[TestFixture]
public class GuardChecks
{
    [Test]
    public void NonZeroArgument_ExposesStoredValue()
    {
        var dependency = new Mock<IAffectingClass>();
        dependency.SetupGet(item => item.Val).Returns(14);
        var subject = new OpenGuard(dependency.Object);

        Assert.That(subject.ReadThroughGuard(6), Is.EqualTo(14));
    }

    [Test]
    public void ZeroArgument_RaisesArgumentException()
    {
        var dependency = new Mock<IAffectingClass>();
        dependency.SetupGet(item => item.Val).Returns(14);
        var subject = new OpenGuard(dependency.Object);

        Assert.Throws<ArgumentException>(() => subject.ReadThroughGuard(0));
    }
}

[TestFixture]
public class PreparedStandInChecks
{
    private Mock<IAffectingClass> _dependency = null!;
    private ClassUnderTest _subject = null!;

    [SetUp]
    public void Prepare()
    {
        _dependency = new Mock<IAffectingClass>();
        _dependency.SetupGet(item => item.Val).Returns(23);
        _subject = new ClassUnderTest(_dependency.Object);
    }

    [TearDown]
    public void Release()
    {
        _subject = null!;
        _dependency = null!;
    }

    [Test]
    public void PreparedValue_BeatsSmallerArgument()
    {
        Assert.That(_subject.PublicMethod(11), Is.EqualTo(23));
    }
}

[TestFixture]
public class InlineStandInChecks
{
    [Test]
    public void Argument_BeatsSmallerPreparedValue()
    {
        var dependency = new Mock<IAffectingClass>();
        dependency.SetupGet(item => item.Val).Returns(4);
        var subject = new ClassUnderTest(dependency.Object);

        Assert.That(subject.PublicMethod(19), Is.EqualTo(19));
    }
}

[TestFixture]
public class PropertyTouchChecks
{
    [Test]
    public void LargerArgument_ReadsStoredValueOnce()
    {
        var dependency = new Mock<IAffectingClass>();
        dependency.SetupGet(item => item.Val).Returns(9);
        var subject = new ClassUnderTest(dependency.Object);

        subject.PublicMethod(41);

        dependency.VerifyGet(item => item.Val, Times.Once);
    }
}

[TestFixture]
public class JoinedAssertionsChecks
{
    [Test]
    public void CeilingAndStaticCall_AreCheckedTogether()
    {
        var dependency = new Mock<IAffectingClass>();
        dependency.SetupGet(item => item.Val).Returns(23);
        var subject = new ClassUnderTest(dependency.Object);

        Assert.Multiple(() =>
        {
            Assert.That(subject.PublicMethod(11), Is.EqualTo(23));
            Assert.That(subject.CallStatic(), Is.EqualTo(2));
        });
    }
}

[TestFixture]
public class NeighborOverrideChecks
{
    [Test]
    public void VirtualNeighbor_CanBeReplacedByStandIn()
    {
        var neighbor = new Mock<AffectingClass>();
        neighbor.Setup(item => item.Method()).Returns(37);
        var subject = new ClassUnderTest2(neighbor.Object);

        Assert.That(subject.CallAffectingMethod(), Is.EqualTo(37));
        neighbor.Verify(item => item.Method(), Times.Once);
    }
}
