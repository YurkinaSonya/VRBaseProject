using System;
using System.Collections.Generic;
using NUnit.Framework;
using VRTextInput.Domain;
using VRTextInput.Unity;
using Zenject;

namespace VRTextInput.Tests
{
    public class TextInputTests
    {
        private EventManager _events;
        private ITextInput _input;
        private IReadOnlyTextDocument _document;

        [SetUp]
        public void SetUp()
        {
            var container = new DiContainer();
            _events = new EventManager();
            container.BindInterfacesAndSelfTo<EventManager>().FromInstance(_events).AsSingle();
            TextInputInstaller.Install(container);
            container.ResolveRoots();
            _input = container.Resolve<ITextInput>();
            _document = container.Resolve<IReadOnlyTextDocument>();
        }

        [TearDown]
        public void TearDown() => ((IDisposable)_document).Dispose();

        [Test]
        public void CanonicallyEquivalentSymbolsHaveTheSameValue()
        {
            Assert.That(TextSymbol.From("e\u0301"), Is.EqualTo(TextSymbol.From("é")));
        }

        [TestCase("")]
        [TestCase("AB")]
        [TestCase("\n")]
        [TestCase("\t")]
        public void EmptyMultipleAndControlSymbolsAreRejected(string value)
        {
            Assert.Throws<ArgumentException>(() => TextSymbol.From(value));
        }

        [Test]
        public void MalformedSurrogatesAreRejected()
        {
            Assert.Throws<ArgumentException>(() => TextSymbol.From("\ud800"));
            Assert.Throws<ArgumentException>(() => TextSymbol.From("\udc00"));
        }

        [Test]
        public void DefaultSymbolAndUnknownEditingCommandAreRejected()
        {
            Assert.Throws<ArgumentException>(() => _input.Type(default));
            Assert.Throws<ArgumentOutOfRangeException>(() => _input.Edit((TextEditOperation)100));
            Assert.That(_document.Snapshot.Revision, Is.Zero);
        }

        [Test]
        public void ZenjectResolvesThePipelineAndEmitsImmutableSnapshots()
        {
            var snapshots = new List<TextSnapshot>();
            using (_events.Subscribe<TextChanged>(e => snapshots.Add(e.Snapshot)))
            {
                _input.Type(TextSymbol.From("A"));
                _input.Type(TextSymbol.From("Б"));
                _input.Type(TextSymbol.From(" "));
            }
            Assert.That(_document.Snapshot.Text, Is.EqualTo("AБ "));
            Assert.That(snapshots[0].Text, Is.EqualTo("A"));
            Assert.That(snapshots[2].Revision, Is.EqualTo(3));
        }

        [Test]
        public void BackspaceRemovesTheWholeSurrogatePair()
        {
            _input.Type(TextSymbol.From("A"));
            _input.Type(TextSymbol.From("\U0001F642"));
            _input.Edit(TextEditOperation.Backspace);
            Assert.That(_document.Snapshot.Text, Is.EqualTo("A"));
        }

        [Test]
        public void CombiningInputNormalizesAcrossKeystrokesAndDeletesTogether()
        {
            _input.Type(TextSymbol.From("e"));
            _input.Type(TextSymbol.From("\u0301"));
            Assert.That(_document.Snapshot.Text, Is.EqualTo("é"));
            _input.Edit(TextEditOperation.Backspace);
            Assert.That(_document.Snapshot.Text, Is.Empty);
        }

        [Test]
        public void EditingEmptyDocumentDoesNotEmitSpuriousChanges()
        {
            var changed = 0;
            using (_events.Subscribe<TextChanged>(_ => ++changed))
            {
                _input.Edit(TextEditOperation.Backspace);
                _input.Edit(TextEditOperation.Clear);
            }
            Assert.That(changed, Is.Zero);
            Assert.That(_document.Snapshot.Revision, Is.Zero);
        }

        [Test]
        public void DisposingDocumentUnsubscribesWithoutStoppingOtherListeners()
        {
            var observed = 0;
            using (_events.Subscribe<SymbolTyped>(_ => ++observed))
            {
                ((IDisposable)_document).Dispose();
                _input.Type(TextSymbol.From("A"));
            }
            Assert.That(_document.Snapshot.Text, Is.Empty);
            Assert.That(observed, Is.EqualTo(1));
        }

        [Test]
        public void SubscriptionCanBeDisposedRepeatedly()
        {
            var observed = 0;
            var subscription = _events.Subscribe<SymbolTyped>(_ => ++observed);
            subscription.Dispose();
            subscription.Dispose();
            _input.Type(TextSymbol.From("A"));
            Assert.That(observed, Is.Zero);
            Assert.That(_document.Snapshot.Text, Is.EqualTo("A"));
        }
    }
}
