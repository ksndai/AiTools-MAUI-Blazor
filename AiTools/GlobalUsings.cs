// --- システム名前空間 ---
global using System.Collections.Concurrent;
global using System.ComponentModel.DataAnnotations;
global using System.Diagnostics;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Net.Http.Json;
global using System.Reflection;
global using System.Runtime.CompilerServices;
global using System.Text;
global using System.Text.Encodings.Web;
global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization;
global using System.Text.RegularExpressions;
global using System.Timers;
global using System.Web;
global using System.Security;
global using System.Windows.Input;
global using System.IO.Compression;
global using System.Globalization;
global using System.Diagnostics.CodeAnalysis;
global using System.Buffers;
global using System.Runtime.InteropServices;
global using System.Buffers.Binary;
global using System.Linq.Expressions;

// --- Microsoft & MAUI 名前空間 ---
global using Microsoft.AspNetCore.Components;
global using Microsoft.EntityFrameworkCore;
global using Microsoft.Extensions.Logging;
global using Microsoft.JSInterop;
global using Microsoft.AspNetCore.Components.Web.Virtualization;
global using Microsoft.AspNetCore.Components.Web;
global using Microsoft.Data.Sqlite;

// --- サードパーティライブラリ ---
global using CommunityToolkit.Maui;
global using CommunityToolkit.Maui.Storage;
global using Google.Apis.Http;
global using Google.Apis.Services;
global using Google.Apis.YouTube.v3;
global using Google.Cloud.TextToSpeech.V1;
global using Google.Api.Gax.Grpc;
global using Grpc.Core;
global using Grpc.Net.Client;
global using Markdig;
global using HtmlAgilityPack;
global using MudBlazor;
global using MudBlazor.Services;
global using Polly;
global using Serilog;
global using Serilog.Core;
global using Serilog.Events;
global using YoutubeExplode;
global using Concentus;
global using Concentus.Oggfile;
global using Force.DeepCloner;

// --- アプリケーション名前空間 ---
global using AiTools.Components.Dialogs;
global using AiTools.Components.Dialogs.Base;
global using AiTools.Components.Shared.Wrapper;
global using AiTools.Core.Services;
global using AiTools.Core.Services.DB;
global using AiTools.Core.Services.Workflow;
global using AiTools.Core.Share;
global using AiTools.Core.Share.Consts;
global using AiTools.Core.Share.Models;
global using AiTools.Core.Share.Utilities;
global using AiTools.Share;
global using AiTools.Share.Models;
global using AiTools.Share.State;
global using AiTools.Share.State.Extensions;
global using AiTools.Share.Utilities;
global using AiTools.Services;
global using AiTools.Services.DB;
global using AiTools.Services.Gemini;
global using AiTools.Services.GoogleCloud;
global using AiTools.Services.News;
global using AiTools.Services.OpenRouter;
global using AiTools.Services.Workflow;
global using AiTools.Services.Workflow.Manager;
global using AiTools.Services.YouTube;
global using AiTools.Services.Settings;
global using AiTools.Services.Base;
global using AiTools.Services.Tts;
global using AiTools.Services.Prompts;

// --- エイリアス ---
global using ILogger = Microsoft.Extensions.Logging.ILogger;
global using Color = MudBlazor.Color;
global using Size = MudBlazor.Size;

#if ANDROID
global using AiTools.Platforms.Android;
global using AiTools.Platforms.Android.Services;
#endif

#if WINDOWS
global using AiTools.Platforms.Windows;
global using AiTools.Platforms.Windows.Services;
#endif