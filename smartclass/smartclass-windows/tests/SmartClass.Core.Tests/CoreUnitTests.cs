using SmartClass.Core.Canvas;
using SmartClass.Core.Localization;
using SmartClass.Core.Models;
using SmartClass.Core.Protocol;
using Xunit;

namespace SmartClass.Core.Tests;

public sealed class LocalizationCatalogTests
{
    [Fact]
    public void ArabicAndEnglish_HaveExactKeyParity_AndNoEmptyValues()
    {
        var arabicKeys = LocalizationCatalog.ArabicKeys.ToHashSet(StringComparer.Ordinal);
        var englishKeys = LocalizationCatalog.EnglishKeys.ToHashSet(StringComparer.Ordinal);

        Assert.NotEmpty(arabicKeys);
        Assert.Equal(arabicKeys.Count, englishKeys.Count);

        foreach (string key in arabicKeys)
        {
            Assert.Contains(key, englishKeys);
            Assert.False(string.IsNullOrWhiteSpace(LocalizationCatalog.Get(LanguageCode.Arabic, key)), $"Empty Arabic value for {key}");
            Assert.False(string.IsNullOrWhiteSpace(LocalizationCatalog.Get(LanguageCode.English, key)), $"Empty English value for {key}");
        }
    }

    [Fact]
    public void DefaultAppSettings_UsesArabicRtl()
    {
        var defaults = new AppSettings();
        Assert.Equal(LanguageCode.Arabic, defaults.Language);
        Assert.True(defaults.Language.IsRightToLeft());
        Assert.False(LanguageCode.English.IsRightToLeft());
    }

    [Fact]
    public void EveryNetworkErrorCode_HasLocalizedArabicAndEnglishMessages()
    {
        foreach (NetworkErrorCode code in Enum.GetValues<NetworkErrorCode>())
        {
            if (code == NetworkErrorCode.None)
            {
                continue;
            }

            string ar = LocalizationCatalog.GetErrorString(LanguageCode.Arabic, code, "detail");
            string en = LocalizationCatalog.GetErrorString(LanguageCode.English, code, "detail");
            Assert.False(string.IsNullOrWhiteSpace(ar));
            Assert.False(string.IsNullOrWhiteSpace(en));
            Assert.NotEqual(ar, en);
        }
    }

    [Theory]
    [InlineData("disconnected_by_teacher")]
    [InlineData("client_disconnected")]
    [InlineData("heartbeat_timeout")]
    [InlineData("server_stopped")]
    [InlineData("replaced_by_new_connection")]
    [InlineData("")]
    public void SessionEndReasons_ResolveDistinctArabicAndEnglishTranslations(string code)
    {
        string ar = LocalizationCatalog.GetSessionEndReasonString(LanguageCode.Arabic, code);
        string en = LocalizationCatalog.GetSessionEndReasonString(LanguageCode.English, code);
        Assert.False(string.IsNullOrWhiteSpace(ar));
        Assert.False(string.IsNullOrWhiteSpace(en));
        Assert.NotEqual(ar, en);
    }
}

public sealed class WhiteboardHistoryAndHitTestTests
{
    [Fact]
    public void UndoRedo_AddStroke_AndClearPage_WorksDeterministically()
    {
        var page = new LessonPage();
        var history = new WhiteboardHistory();

        var stroke = new VectorStroke
        {
            ColorHex = "#38BDF8",
            NormalizedThickness = 0.004,
            Points = [new StrokePoint(0.1, 0.1), new StrokePoint(0.5, 0.5)]
        };

        history.ExecuteCommand(new AddStrokeCommand(page, stroke));
        Assert.Single(page.Strokes);
        Assert.True(history.CanUndo);
        Assert.False(history.CanRedo);

        Assert.True(history.Undo());
        Assert.Empty(page.Strokes);
        Assert.False(history.CanUndo);
        Assert.True(history.CanRedo);

        Assert.True(history.Redo());
        Assert.Single(page.Strokes);

        history.ExecuteCommand(new ClearPageAnnotationsCommand(page));
        Assert.Empty(page.Strokes);

        Assert.True(history.Undo());
        Assert.Single(page.Strokes);
    }

    [Fact]
    public void HitTestHelper_DetectsStrokeAndShapeIntersectionsAccurately()
    {
        var stroke = new VectorStroke
        {
            NormalizedThickness = 0.005,
            Points = [new StrokePoint(0.1, 0.2), new StrokePoint(0.6, 0.2)]
        };

        Assert.True(HitTestHelper.IsPointNearStroke(stroke, 0.35, 0.205, 0.015));
        Assert.False(HitTestHelper.IsPointNearStroke(stroke, 0.35, 0.5, 0.015));

        var rect = new VectorShape
        {
            ShapeType = ShapeType.Rectangle,
            NormalizedThickness = 0.004,
            StartX = 0.2,
            StartY = 0.2,
            EndX = 0.6,
            EndY = 0.6
        };

        // Near top edge
        Assert.True(HitTestHelper.IsPointNearShape(rect, 0.4, 0.205, 0.015));
        // Center interior should not hit border-only shape
        Assert.False(HitTestHelper.IsPointNearShape(rect, 0.4, 0.4, 0.015));
    }
}

public sealed class ProtocolSerializerTests
{
    [Fact]
    public void EnvelopeRoundTrip_PreservesTypeSessionAndPayload()
    {
        var authReq = new AuthRequestPayload
        {
            DeviceId = "tab-s9-001",
            DeviceName = "Galaxy Tab S9",
            Pin = "654321",
            AppVersion = "1.0.0"
        };

        string json = ProtocolSerializer.SerializeEnvelope(
            ProtocolMessageTypes.AuthRequest,
            "session-abc-123",
            sequence: 7,
            authReq);

        Assert.True(ProtocolSerializer.TryDeserializeEnvelope(json, out var parsed));
        Assert.NotNull(parsed);
        Assert.Equal(1, parsed!.Version);
        Assert.Equal(ProtocolMessageTypes.AuthRequest, parsed.Type);
        Assert.Equal("session-abc-123", parsed.SessionId);
        Assert.Equal(7, parsed.Sequence);

        var decoded = ProtocolSerializer.DeserializePayload<AuthRequestPayload>(parsed);
        Assert.NotNull(decoded);
        Assert.Equal("Galaxy Tab S9", decoded!.DeviceName);
        Assert.Equal("654321", decoded.Pin);
    }

    [Fact]
    public void TryDeserializeEnvelope_RejectsMalformedJson()
    {
        Assert.False(ProtocolSerializer.TryDeserializeEnvelope("{not valid json", out _));
        Assert.False(ProtocolSerializer.TryDeserializeEnvelope("", out _));
    }
}
