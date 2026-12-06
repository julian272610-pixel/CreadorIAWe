using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Http.Features;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);
const long MaxVideoBytes = 1L * 1024L * 1024L * 1024L * 1024L;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = MaxVideoBytes + (2L * 1024L * 1024L));
builder.Services.Configure<FormOptions>(options => options.MultipartBodyLengthLimit = MaxVideoBytes + (2L * 1024L * 1024L));
var app = builder.Build();
app.UseStaticFiles();
var liveCaptures = new ConcurrentDictionary<string, LiveCaptureJob>();

app.MapGet("/", () => Results.Content("""
<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="theme-color" content="#06143b">
<title>MARY | Generador de Clips</title>
<style>
:root{--navy:#06143b;--navy2:#081d50;--blue:#1263ee;--cyan:#28d7ff;--ink:#102451;--muted:#64748b;--line:#dce8fb;--paper:#f7faff}
*{box-sizing:border-box}
[hidden]{display:none!important}
html{scroll-behavior:smooth}
body{margin:0;font-family:Inter,Segoe UI,Arial,sans-serif;background:var(--navy);color:#fff}
button,input,select,textarea{font:inherit}
button{cursor:pointer}
.site-header{position:sticky;top:0;z-index:50;background:rgba(4,15,43,.94);backdrop-filter:blur(16px);border-bottom:1px solid rgba(83,164,255,.24)}
.header-inner{max-width:1440px;margin:auto;min-height:76px;padding:12px 28px;display:flex;align-items:center;gap:28px}
.brand{display:flex;align-items:center;gap:10px;text-decoration:none;color:white;font-size:27px;font-weight:900;letter-spacing:1.5px;white-space:nowrap}
.brand-mark{display:grid;place-items:center;width:42px;height:42px;border-radius:14px;background:linear-gradient(145deg,#27e4ff,#1263ee 58%,#0b2f91);box-shadow:0 0 22px #168cff88;color:white;font-size:24px;font-weight:900}
.main-nav{display:flex;align-items:center;gap:8px;margin-left:auto}
.main-nav a{color:#d9e8ff;text-decoration:none;font-size:14px;padding:11px 14px;border-radius:11px;transition:.2s}
.main-nav a:hover,.main-nav a.current{background:#1559c9;color:#fff;box-shadow:0 5px 18px #0757db55}
.header-cta{border:1px solid #63dfff;background:linear-gradient(110deg,#0759db,#1748bd);color:#fff;padding:12px 18px;border-radius:30px;font-weight:800;box-shadow:0 0 20px #008cff55;white-space:nowrap}
.mobile-toggle{display:none;margin-left:auto;border:1px solid #2d65b8;background:#102b63;color:white;border-radius:10px;padding:10px 13px}
.page{max-width:1440px;margin:auto;padding:26px 28px 48px}
.hero{position:relative;overflow:hidden;min-height:390px;padding:42px 48px;border-radius:28px;background:radial-gradient(circle at 14% 85%,#0879ff 0,transparent 30%),radial-gradient(circle at 88% 20%,#114fcb 0,transparent 33%),linear-gradient(115deg,#061a4e 0%,#073a9b 53%,#06183f 100%);border:1px solid #2c91ff;box-shadow:0 18px 55px #001b58aa,inset 0 0 45px #1d70ff30;display:grid;grid-template-columns:minmax(0,1fr) 330px;align-items:center;gap:20px}
.hero:before,.hero:after{content:"";position:absolute;border:1px solid #56d8ff55;border-radius:50%;pointer-events:none}
.hero:before{width:530px;height:530px;right:-100px;top:-300px;box-shadow:0 0 45px #1b9dff33}
.hero:after{width:380px;height:380px;left:-230px;bottom:-280px}
.hero-copy,.hero-art{position:relative;z-index:1}
.pill{display:inline-flex;align-items:center;gap:8px;padding:8px 13px;border:1px solid #8aeaff88;border-radius:30px;background:#ffffff17;color:#d8f7ff;font-size:12px;font-weight:800;letter-spacing:1.2px}
.hero h1{font-size:clamp(58px,8vw,100px);line-height:.94;letter-spacing:2px;margin:22px 0 13px;font-weight:950;text-shadow:0 5px 0 #093c93,0 0 26px #29caff88}
.hero-subtitle{display:inline-block;padding:10px 18px;border:1px solid #8be9ff;border-radius:30px;background:linear-gradient(90deg,#075ce4,#1743bc);font-size:clamp(15px,2vw,21px);font-weight:800;box-shadow:0 0 20px #29c7ff66}
.hero-tagline{margin:18px 0 0;color:#fff;font-size:clamp(18px,2.5vw,27px);font-style:italic;font-weight:700}
.hero-tagline span{color:#ffe66b}
.hero-description{max-width:640px;color:#dceaff;line-height:1.7;margin:13px 0 0;font-size:14px}
.hero-art{height:275px;display:grid;place-items:center}
.robot{position:relative;width:230px;height:245px;filter:drop-shadow(0 0 22px #20cfff9c)}
.robot-head{position:absolute;top:9px;left:31px;width:168px;height:142px;border-radius:48% 48% 42% 42%;background:linear-gradient(145deg,#fff,#c4e4ff 47%,#6a9bd1);border:5px solid #b4eaff;box-shadow:inset -10px -10px 15px #3269a8,0 0 0 5px #0d54ca,0 0 30px #23d7ff}
.robot-face{position:absolute;inset:17px 13px 20px;border-radius:42%;background:linear-gradient(145deg,#06143a,#0c2861);display:flex;align-items:center;justify-content:center;gap:22px;box-shadow:inset 0 0 19px #1a7cff}
.robot-eye{width:17px;height:27px;border-radius:50%;background:#27e5ff;box-shadow:0 0 13px #27e5ff}
.robot-smile{position:absolute;width:39px;height:17px;border-bottom:4px solid #26dcff;border-radius:0 0 30px 30px;bottom:21px}
.robot-ear{position:absolute;top:48px;width:23px;height:52px;border-radius:10px;background:linear-gradient(90deg,#5ba8e9,#f6fcff);border:3px solid #c6f2ff}
.robot-ear.left{left:18px}.robot-ear.right{right:18px}
.robot-body{position:absolute;bottom:0;left:57px;width:116px;height:103px;border-radius:35px 35px 22px 22px;background:linear-gradient(145deg,#f7fdff,#78b7ee 65%,#2365b7);border:4px solid #9eeaff;box-shadow:inset -8px -8px 13px #164b91}
.robot-badge{position:absolute;left:85px;bottom:23px;width:60px;height:51px;border-radius:15px;background:linear-gradient(145deg,#0748c2,#061d66);border:2px solid #26ddff;display:grid;place-items:center;color:#fff;font-size:30px;font-weight:950;text-shadow:0 0 10px #25dfff}
.float-icon{position:absolute;display:grid;place-items:center;width:49px;height:49px;border-radius:15px;background:linear-gradient(145deg,#fff,#d6ecff);color:#0755c9;font-size:25px;box-shadow:0 0 20px #18cfff88;border:1px solid #7ee9ff}
.float-icon.one{right:3px;top:24px}.float-icon.two{left:0;bottom:45px}.float-icon.three{right:0;bottom:20px}
.section-heading{display:flex;justify-content:space-between;align-items:end;gap:15px;margin:34px 3px 17px}
.section-heading h2{margin:0;font-size:25px;letter-spacing:-.4px}.section-heading p{margin:6px 0 0;color:#b8d3ff;font-size:13px}
.section-kicker{color:#55dcff;font-size:11px;font-weight:900;letter-spacing:1.8px;text-transform:uppercase;margin-bottom:8px}
.tools-grid{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:20px}
.tool-card{position:relative;min-height:210px;border:1px solid #d0e6ff;border-radius:24px;background:linear-gradient(135deg,#fff 0%,#edf5ff 72%,#dceaff 100%);color:var(--ink);padding:23px;display:grid;grid-template-columns:135px minmax(0,1fr) auto;align-items:center;gap:18px;text-align:left;box-shadow:0 9px 30px #001a4f55,inset 0 1px 0 #fff;transition:transform .2s,box-shadow .2s}
.tool-card:hover{transform:translateY(-5px);box-shadow:0 17px 35px #0078ff44,0 0 0 2px #58cfff}
.tool-icon{width:126px;height:126px;border-radius:50%;display:grid;place-items:center;font-size:54px;color:white;background:radial-gradient(circle at 33% 26%,#3098ff,#0757dc 56%,#05256e 100%);border:5px solid #9bdfff;box-shadow:0 0 0 4px #d9f4ff,0 0 25px #168fff77,inset 0 0 18px #8deaff66}
.tool-copy h3{font-size:23px;line-height:1.15;margin:0 0 9px;font-weight:900;letter-spacing:-.5px}
.tool-copy p{font-size:13px;color:#435b80;line-height:1.55;margin:0 0 12px}
.tool-points{display:flex;flex-wrap:wrap;gap:7px 12px;color:#1c4d91;font-size:11px;font-weight:700}
.tool-points span:before{content:"✓";display:inline-grid;place-items:center;margin-right:5px;width:16px;height:16px;border-radius:50%;background:#1263ee;color:white;font-size:10px}
.tool-action{align-self:start;margin-top:14px;border:0;border-radius:30px;background:linear-gradient(110deg,#0875f9,#103eb8);padding:13px 16px;color:#fff;font-size:13px;font-weight:850;white-space:nowrap;box-shadow:0 7px 16px #1456bd38}
.tool-action:hover{filter:brightness(1.1)}
.benefits{display:grid;grid-template-columns:repeat(4,1fr);gap:10px;margin:28px 3px 0;padding:17px 20px;border:1px solid #2f9cff;border-radius:20px;background:linear-gradient(100deg,#09245e,#06143b);box-shadow:0 0 24px #0759d744}
.benefit{display:flex;align-items:center;justify-content:center;gap:11px;color:#e8f4ff;font-weight:700;font-size:13px;border-right:1px solid #4c82c8;padding:5px 12px}
.benefit:last-child{border:0}.benefit b{font-size:25px;color:#36d9ff}
.bottom-cta{display:flex;align-items:center;justify-content:center;gap:18px;text-align:center;padding:33px 10px 9px;color:#f3f8ff;font-size:clamp(18px,2.5vw,27px);font-style:italic;font-weight:750}
.bottom-cta span{color:#ffe35e}
.cta-button{background:linear-gradient(110deg,#086dff,#1038b3);border:1px solid #78e8ff;color:white;border-radius:30px;padding:14px 22px;font-size:14px;font-weight:850;box-shadow:0 0 20px #058cff77;font-style:normal}
.work-area{margin-top:35px;scroll-margin-top:95px}
.tool-panel{display:none;background:#fff;color:var(--ink);border-radius:22px;padding:26px;border:1px solid #d7e7fb;box-shadow:0 12px 35px #00174455}
.tool-panel.visible{display:block;animation:appear .25s ease}
@keyframes appear{from{opacity:0;transform:translateY(8px)}to{opacity:1;transform:translateY(0)}}
.subtool-grid{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:12px;margin:20px 0 22px}
.subtool-card{display:flex;flex-direction:column;align-items:flex-start;gap:7px;min-height:132px;padding:16px;border:1px solid #d8e7fa;border-radius:16px;background:linear-gradient(145deg,#fafdff,#eaf3ff);color:#15335f;text-align:left;transition:.18s}
.subtool-card:hover{transform:translateY(-3px);border-color:#60aaff;box-shadow:0 9px 20px #1456bd1b}
.subtool-card>span{display:grid;place-items:center;width:39px;height:39px;border-radius:12px;background:#d9eaff;color:#1456b8;font-size:22px}
.subtool-card strong{font-size:14px}.subtool-card small{font-size:11px;line-height:1.45;color:#58708f}
.nested-workspace{align-items:start}.nested-box{min-width:0;padding:18px;border:1px solid #e0eaf7;border-radius:17px;background:#fbfdff}
.nested-box h3{margin:0 0 6px;color:#173763;font-size:17px}.nested-box>p{margin:0 0 13px;color:#687e9c;font-size:12px;line-height:1.55}
.panel-head{display:flex;align-items:flex-start;justify-content:space-between;gap:18px;margin-bottom:18px}
.panel-head h2{margin:0 0 5px;font-size:24px}.panel-head p{margin:0;color:#64748b;font-size:13px;line-height:1.5}
.close-panel{border:0;border-radius:10px;background:#eaf2ff;color:#174da0;padding:9px 12px;font-weight:800}
.field-label{display:block;font-size:13px;font-weight:850;margin:16px 0 8px;color:#18345f}
.field,select,textarea{width:100%;padding:13px 14px;border:1px solid #d7e2f2;border-radius:12px;background:#f8fbff;color:#142b50;outline:none}
.field:focus,select:focus,textarea:focus{border-color:#3185f5;box-shadow:0 0 0 3px #2b8bff1b}
textarea{min-height:110px;resize:vertical}
.primary-button{border:0;border-radius:12px;padding:13px 18px;background:linear-gradient(100deg,#0875f9,#1742bb);color:#fff;font-weight:850;box-shadow:0 7px 15px #1657bc30}
.secondary-button{border:1px solid #c5d9f4;border-radius:12px;padding:12px 16px;background:#edf5ff;color:#1754a4;font-weight:800}
.field-help{font-size:12px;color:#64748b;line-height:1.5;margin:7px 0 0}.consent-row{display:flex;align-items:flex-start;gap:10px;padding:12px;border:1px solid #bfd7f5;border-radius:12px;background:#f0f6ff;color:#193b69;font-size:13px}.consent-row input{margin-top:2px}
.panel-note{margin-top:15px;padding:12px 14px;border-radius:12px;background:#eff6ff;color:#48617f;font-size:12px;line-height:1.55}
.panel-grid{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:16px}
.radio-row{display:flex;gap:10px;flex-wrap:wrap}.radio-pill{display:flex;align-items:center;gap:7px;background:#f1f6ff;border:1px solid #d8e6f8;border-radius:11px;padding:11px 13px;font-size:13px;color:#23456f}
.output{display:none;margin-top:17px;padding:17px;border:1px solid #d9e8fa;background:#f3f7ff;border-radius:13px;white-space:pre-wrap;line-height:1.65;overflow-wrap:anywhere;color:#20395f}
.output.visible{display:block}
.output button{margin-top:12px}
.download-link{display:inline-block;margin-top:12px;padding:11px 16px;border-radius:10px;background:#1263ee;color:#fff;text-decoration:none;font-weight:850}
.clip-downloads{display:flex;flex-direction:column;align-items:flex-start;gap:8px;margin-top:10px}.clip-downloads .download-link{display:block;max-width:100%;overflow-wrap:anywhere}
.clip-result-item{width:100%;padding:12px;border:1px solid #cbdcf3;border-radius:12px;background:#fff}.clip-result-detail{margin-bottom:8px;color:#23456f;font-size:12px;line-height:1.55}
.image-results{display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:13px;margin-top:18px}
.image-card{overflow:hidden;border:1px solid #dce7f5;border-radius:13px;background:#fff}
.image-card img{display:block;width:100%;height:150px;object-fit:cover;background:#eaf1fa}
.image-meta{padding:10px;font-size:11px;color:#526781;line-height:1.4;overflow-wrap:anywhere}
.image-meta strong{display:block;color:#19345b;margin-bottom:5px}
.image-meta a{color:#075dc9;text-decoration:none;font-weight:800}
.generator{margin-top:30px;background:#fff;color:var(--ink);border-radius:22px;padding:25px;border:1px solid #d7e7fb;box-shadow:0 12px 35px #00174455;scroll-margin-top:95px}
.generator h2{margin:0 0 7px;font-size:23px}.generator>p{margin:0;color:#64748b;font-size:13px}
.generator-actions{display:flex;gap:10px;flex-wrap:wrap}
.library{margin-top:25px;background:#fff;color:var(--ink);border:1px solid #d7e7fb;border-radius:20px;padding:22px;scroll-margin-top:95px}
.library h2{margin:0 0 15px;font-size:21px}
.saved-item{padding:13px 0;border-bottom:1px solid #e4edf8;font-size:13px;line-height:1.55;overflow-wrap:anywhere}
.saved-item button{margin:8px 8px 0 0;padding:8px 11px;border:0;border-radius:8px;background:#e3efff;color:#174da0;font-weight:750}
.empty{color:#6b7c95;font-size:13px}
.site-footer{max-width:1440px;margin:auto;padding:0 28px 26px;color:#91b7e8;font-size:11px;text-align:center}
@media(max-width:1120px){.tool-card{grid-template-columns:105px minmax(0,1fr);gap:15px}.tool-icon{width:100px;height:100px;font-size:45px}.tool-action{grid-column:2;justify-self:start;margin-top:0}.tool-copy h3{font-size:20px}}
@media(max-width:820px){.header-inner{padding:11px 16px}.main-nav{display:none;position:absolute;top:68px;left:12px;right:12px;padding:10px;background:#071a49;border:1px solid #245ba0;border-radius:14px;flex-direction:column;align-items:stretch}.main-nav.open{display:flex}.main-nav a{padding:13px}.header-cta{display:none}.mobile-toggle{display:block}.page{padding:18px 16px 35px}.hero{grid-template-columns:1fr;padding:30px 25px;min-height:0}.hero-art{position:absolute;right:15px;bottom:5px;transform:scale(.72);transform-origin:bottom right;opacity:.7}.hero-copy{max-width:75%;z-index:2}.hero h1{font-size:65px}.hero-subtitle{font-size:14px}.hero-description{font-size:13px}.tools-grid{gap:13px}.tool-card{min-height:185px;padding:17px;grid-template-columns:80px minmax(0,1fr)}.tool-icon{width:76px;height:76px;font-size:34px;border-width:3px}.tool-copy h3{font-size:18px}.tool-copy p{font-size:12px}.tool-points{font-size:10px}.benefits{grid-template-columns:repeat(2,1fr)}.benefit:nth-child(2){border-right:0}.benefit:nth-child(3),.benefit:nth-child(4){border-top:1px solid #4c82c8}.image-results{grid-template-columns:repeat(3,minmax(0,1fr))}}
@media(max-width:560px){.brand{font-size:22px}.brand-mark{width:37px;height:37px}.hero{padding:27px 20px}.hero-copy{max-width:100%}.hero h1{font-size:58px;margin-top:17px}.hero-art{opacity:.15;right:-25px;bottom:-20px;transform:scale(.8)}.hero-description{max-width:92%}.section-heading h2{font-size:21px}.tools-grid{grid-template-columns:1fr}.tool-card{min-height:160px;grid-template-columns:82px minmax(0,1fr);padding:16px}.tool-icon{width:78px;height:78px}.tool-action{grid-column:2}.benefits{padding:12px 8px}.benefit{font-size:11px;padding:9px 4px;justify-content:flex-start}.benefit b{font-size:21px}.bottom-cta{flex-direction:column;padding-top:25px}.panel-grid{grid-template-columns:1fr}.subtool-grid{grid-template-columns:repeat(2,minmax(0,1fr))}.tool-panel,.generator{padding:19px}.image-results{grid-template-columns:repeat(2,minmax(0,1fr))}.image-card img{height:130px}.panel-head{gap:8px}.panel-head h2{font-size:20px}}

/* MARY: modo exclusivo de extracciÃ³n de clips */
#panel-buscador { display: none !important; }
.tools-grid { grid-template-columns: minmax(0, 700px); justify-content: center; }
.tool-card { width: 100%; }
.site-header{position:fixed;left:0;top:0;bottom:0;width:225px;height:100vh;z-index:100;background:linear-gradient(180deg,#071a46,#030d27);border-right:1px solid #1769bd;border-bottom:0;overflow-y:auto}.header-inner{height:100%;padding:25px 16px;display:flex;flex-direction:column;align-items:stretch;gap:25px}.brand{justify-content:center;font-size:29px;margin-bottom:12px}.main-nav{display:flex;flex-direction:column;align-items:stretch;gap:9px;margin:0;width:100%}.main-nav a{display:block;padding:14px 13px;border:1px solid transparent;border-radius:12px}.main-nav a:hover,.main-nav a.current{background:#103c82;border-color:#2388ef}.header-cta{width:100%;margin-top:12px;border-radius:12px;padding:14px 8px}.mobile-toggle{display:none}.page{max-width:none;margin:0 0 0 225px;padding:28px 28px 45px}.site-footer{margin-left:225px}@media(max-width:820px){.site-header{position:relative;width:100%;height:auto;bottom:auto;overflow:visible}.header-inner{height:auto;padding:12px 16px;flex-direction:row;align-items:center;gap:12px}.brand{justify-content:flex-start;margin:0;font-size:24px}.main-nav{display:none;position:absolute;top:68px;left:12px;right:12px;width:auto;padding:10px;background:#071a49;border:1px solid #245ba0;border-radius:14px;flex-direction:column}.main-nav.open{display:flex}.header-cta{display:none}.mobile-toggle{display:block;margin-left:auto}.page{margin:0;padding:18px 16px 35px}.site-footer{margin-left:0}}

/* PANEL DE PERSONALIZACION MARY */
.mary-theme-panel {
  position: fixed;
  z-index: 40;
  top: 22px;
  right: 18px;
  width: 205px;
  max-height: calc(100vh - 44px);
  overflow-y: auto;
  padding: 17px 13px;
  border: 1px solid #2788dc;
  border-radius: 17px;
  background: linear-gradient(180deg,#0b2456,#06132f);
  box-shadow: 0 12px 35px #0008;
  color: #fff;
}
.theme-title {font-size:13px;font-weight:900;letter-spacing:1px;color:#62e5ff}
.mary-theme-panel>p {font-size:11px;color:#b9d8ff;margin:6px 0 13px}
.theme-list {display:flex;flex-direction:column;gap:7px}
.theme-option {
  display:flex;align-items:center;gap:9px;width:100%;
  padding:8px;border:1px solid #315a91;border-radius:10px;
  background:#102d60;color:#fff;text-align:left;
  font-size:11px;font-weight:750;cursor:pointer;
}
.theme-option:hover {background:#17488d;border-color:#5adfff}
.theme-option span {width:24px;height:24px;flex:none;border-radius:8px;border:1px solid #ffffff66}
@media(max-width:1250px) {
  .mary-theme-panel {position:relative;top:auto;right:auto;width:auto;max-height:none;margin:22px 0 0}
  .theme-list {display:grid;grid-template-columns:repeat(2,minmax(0,1fr))}
}
@media(max-width:560px) {
  .mary-theme-panel {padding:14px}
  .theme-list {grid-template-columns:1fr 1fr}
}

/* ENCABEZADO Y TEMAS MARY */
.brand {font-size:20px;gap:8px;letter-spacing:1px}
.brand-mark {width:34px;height:34px;border-radius:11px;font-size:19px}
.theme-toggle {
  position:fixed;top:18px;right:24px;z-index:160;
  width:43px;height:43px;border-radius:13px;
  border:1px solid #3c9fe8;
  background:linear-gradient(145deg,#123c79,#071a42);
  color:#fff;font-size:21px;
  box-shadow:0 0 17px #168cff55;cursor:pointer
}
.theme-toggle:hover {background:#1559a8;transform:translateY(-2px)}
.mary-theme-panel {display:none;position:fixed;top:72px;right:22px;width:245px;z-index:150}
.mary-theme-panel.theme-open {display:block}
@media(max-width:820px) {
  .theme-toggle {top:14px;right:65px}
  .mary-theme-panel {top:65px;right:12px;width:min(270px,calc(100vw - 24px))}
}

/* MARY Generador de Clips: nueva interfaz principal */
.menu-static{display:block;padding:14px 13px;color:#d9e8ff;font-size:14px;border-radius:12px;opacity:.9;cursor:default}
.home-heading{padding:4px 0 22px;margin-bottom:20px;border-bottom:1px solid #e4edf8}
.home-heading h1{font-size:clamp(30px,4vw,43px);color:#102b59;margin:15px 0 8px;letter-spacing:-1px}
.home-heading p{color:#64748b;line-height:1.6;margin:0 0 10px}
.home-heading strong{color:#1559b8;font-size:13px}
#panel-clips{display:block!important;max-width:1050px;margin:0 auto}
.work-area{margin-top:8px}
.page{min-height:calc(100vh - 30px)}
.platform-badges{display:flex;gap:9px;flex-wrap:wrap;margin-top:12px}
.platform{display:inline-flex;align-items:center;gap:8px;border-radius:10px;padding:9px 12px;font-size:12px;font-weight:850;color:#fff}
.platform b{font-size:9px;letter-spacing:.6px;padding:4px 6px;border-radius:5px;background:#ffffff25}
.platform.youtube{background:#d71920}.platform.tiktok{background:#111827}.platform.facebook{background:#1877f2}
.clip-results{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:14px;margin-top:18px}
.clip-result-item{min-width:0;padding:13px;border:1px solid #d6e4f5;border-radius:15px;background:#fff}
.clip-result-item video{width:100%;max-height:420px;aspect-ratio:9/16;object-fit:contain;background:#08152d;border-radius:10px}
.clip-result-detail{margin:8px 0;color:#23456f;font-size:12px;line-height:1.55}
.clip-result-actions{display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap}
.clip-result-actions label{font-size:12px;color:#29466e;font-weight:750}
.results-toolbar{display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap;margin-top:20px;padding:13px;border:1px solid #cfe0f5;border-radius:12px;background:#f3f7ff;color:#173763}
.results-toolbar label{font-size:13px;font-weight:800}
@media(max-width:700px){.clip-results{grid-template-columns:1fr}.panel-grid{grid-template-columns:1fr}.home-heading h1{font-size:30px}.tool-panel{padding:16px!important}.panel-head{margin-bottom:12px}}


/* MARY · diseño azul profesional basado en la referencia aprobada */
#panel-clips{max-width:none!important;margin:0!important}
#clipAviso:empty{display:none!important}
body{background:#06143b;color:#fff}
.site-header{position:fixed;inset:0 auto 0 0;width:210px;height:100vh;background:linear-gradient(180deg,#06194a,#020c29);border-right:2px solid #0879e8;box-shadow:5px 0 24px #00133f88;overflow:hidden}
.header-inner{height:100%;padding:20px 12px;display:flex;flex-direction:column;align-items:stretch;gap:26px}
.brand{justify-content:flex-start;gap:10px;color:#fff;font-size:30px;margin:0 8px 14px;letter-spacing:1px}.brand-mark{width:48px;height:48px;border-radius:14px;font-size:27px;box-shadow:0 0 22px #12bfff}.brand small{display:block;font-size:13px;letter-spacing:0;font-weight:600;color:#d8eaff;margin-top:2px}
.main-nav{display:flex;flex-direction:column;align-items:stretch;gap:8px;margin:0;width:100%}.main-nav a,.menu-static{display:block;padding:15px 13px;border:1px solid transparent;border-radius:13px;color:#f0f6ff;font-size:15px}.main-nav a.current,.main-nav a:hover{background:linear-gradient(90deg,#087bff,#0646c9);border-color:#53d9ff;box-shadow:0 0 16px #078cff66}.menu-static{opacity:1;cursor:default}
.mobile-toggle{display:none}.faith-side{margin-top:auto;text-align:center;padding:15px 5px 8px;color:#fff;font-size:19px;font-style:italic;line-height:1.25;text-shadow:0 2px 10px #007bff}.faith-side .cross{font-size:58px;color:#ffe47b;text-shadow:0 0 18px #ffc84b}.faith-side em{display:inline-block;color:#ffdf42;font-size:28px;margin-top:5px}.faith-side span{display:block;margin-top:15px;font-size:23px}
.page{max-width:none;margin:0 0 0 210px;padding:14px 18px 20px;min-height:100vh;background:radial-gradient(ellipse at 45% 0,#0c43a4 0,transparent 42%),#071a4c}.mary-hero{min-height:235px;padding:28px 34px 25px 300px;grid-template-columns:minmax(0,1fr) 230px;gap:10px;border-radius:25px;background:radial-gradient(circle at 12% 80%,#138cff 0,transparent 28%),linear-gradient(110deg,#06205e,#0753c6 55%,#061849);border:1px solid #26bfff;box-shadow:0 10px 35px #00123e,inset 0 0 36px #168fff55;overflow:hidden}
.hero-welcome{display:block;font-size:clamp(32px,4.3vw,58px);font-weight:950;font-style:italic;color:#fff;text-shadow:0 3px 8px #001d66}.hero-welcome b{color:#00e2ff}.mary-hero h1{font-size:clamp(30px,4vw,52px);line-height:1.05;margin:12px 0 8px;padding:8px 20px;border:2px solid #72eaff;border-radius:30px;background:linear-gradient(90deg,#075ce4,#1238ba);box-shadow:0 0 20px #19cfff;font-style:italic;letter-spacing:0}.mary-hero .hero-subtitle{margin:0;padding:0;border:0;background:none;box-shadow:none;font-size:clamp(15px,1.8vw,22px);font-style:italic;color:#fff}
.hero-robot{position:absolute;left:30px;bottom:-6px;width:245px;height:225px;filter:drop-shadow(0 0 18px #1adfff)}.robot-head{position:absolute;top:0;left:35px;width:160px;height:135px;border:6px solid #c9f5ff;border-radius:48% 48% 40% 40%;background:linear-gradient(145deg,#fff,#82b9ec);box-shadow:0 0 0 4px #0759cf,inset -8px -8px 15px #3269a8}.robot-face{position:absolute;inset:15px 12px 18px;border-radius:42%;background:linear-gradient(145deg,#06143a,#0b2b70);display:flex;align-items:center;justify-content:center;gap:23px;box-shadow:inset 0 0 20px #1a7cff}.robot-face i{width:15px;height:24px;border-radius:50%;background:#20e6ff;box-shadow:0 0 13px #20e6ff}.robot-face b{position:absolute;width:36px;height:15px;bottom:17px;border-bottom:4px solid #27e4ff;border-radius:0 0 30px 30px}.robot-ear{position:absolute;top:40px;width:23px;height:49px;border:3px solid #c6f2ff;border-radius:9px;background:#5ba8e9}.robot-ear.left{left:-17px}.robot-ear.right{right:-17px}.robot-body{position:absolute;left:67px;bottom:0;width:105px;height:100px;border:4px solid #9eeaff;border-radius:32px 32px 20px 20px;background:linear-gradient(145deg,#fff,#5d9fe1);display:grid;place-items:center;color:#fff;font-size:38px}.robot-hand{position:absolute;right:5px;top:92px;font-size:48px}.hero-side-note{font-size:23px;line-height:1.1;font-weight:850;font-style:italic;color:#fff;text-align:center;transform:rotate(-5deg);text-shadow:0 2px 8px #00113e}.hero-side-note b{color:#ffe45b}.hero-people{display:flex;gap:8px;margin-top:13px;transform:rotate(5deg)}.hero-people span{padding:8px 13px;border:1px solid #66eaff;border-radius:14px;background:linear-gradient(100deg,#075ce4,#061d70);font-size:18px}.free-tag{position:absolute;right:115px;top:12px;padding:10px 18px;border:1px solid #ffe65e;border-radius:30px;background:#0638a8;color:#ffe849;font-weight:900}.user-tag{position:absolute;right:22px;top:13px;width:47px;height:47px;border:2px solid #8aeaff;border-radius:50%;background:#062d91;color:white;display:grid;place-items:center;font-size:28px}
.work-area{margin-top:12px}.tool-panel{display:block!important;max-width:none;padding:0!important;border:0;background:transparent;box-shadow:none}.mary-work-grid{display:grid;grid-template-columns:minmax(0,1.08fr) minmax(0,.92fr);gap:14px;align-items:stretch}.mary-left-column{display:flex;flex-direction:column;gap:14px}.mary-step-card,.mary-results-card{border:2px solid #82dfff;border-radius:22px;background:linear-gradient(145deg,#f8fcff,#cfe6ff);color:#092b78;padding:14px;box-shadow:0 7px 22px #001b57aa,inset 0 1px 0 #fff}.step-title{display:flex;align-items:center;gap:10px;margin-bottom:12px}.step-title b{display:grid;place-items:center;width:48px;height:48px;border-radius:50%;background:linear-gradient(145deg,#1649c9,#061d77);border:3px solid #b7eaff;color:white;font-size:30px;box-shadow:0 0 13px #188bff}.step-title span{padding:8px 18px;border-radius:30px;background:linear-gradient(90deg,#075ce4,#052c9c);color:#fff;font-size:clamp(15px,1.6vw,22px);font-weight:900;box-shadow:0 0 14px #168cff}
.source-tiles{display:grid;grid-template-columns:1fr 1.1fr 1fr;gap:9px}.source-tile{position:relative;min-height:145px;padding:12px 7px 10px;border:1px solid #73cfff;border-radius:17px;background:linear-gradient(145deg,#fff,#dcecff);color:#082f9d;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:4px;box-shadow:0 4px 10px #0755b833}.source-tile:hover{border-color:#057cff;box-shadow:0 0 0 2px #28cfff,0 5px 15px #0755b855}.source-symbol{height:62px;display:grid;place-items:center;font-size:54px;font-weight:950}.film-symbol{width:78px;border:8px dotted #0872e9;border-radius:10px;color:#fff;background:linear-gradient(135deg,#26c8ff,#0752d9);font-size:35px}.platforms-symbol{display:flex;gap:5px;align-items:center}.platforms-symbol i{font-style:normal;display:grid;place-items:center;width:48px;height:42px;border-radius:10px;background:#e21b24;color:#fff;font-size:29px}.platforms-symbol i+ i{background:#101827}.source-tile strong{font-size:clamp(12px,1.25vw,17px);font-weight:950}.source-tile small{font-size:11px;font-weight:750;text-align:center}.folder-symbol{font-size:53px}.live-chip{position:absolute;top:-9px;right:6px;padding:4px 8px;border-radius:8px;background:#ed162b;color:#fff;font-size:10px;font-weight:950}.source-detail{margin-top:12px;padding:10px;border-radius:12px;background:#e8f3ff;border:1px solid #b9d9f8}.field-label{display:block;color:#0b347e;font-size:12px;font-weight:900;margin:8px 0 6px}.field{width:100%;padding:10px 12px;border:1px solid #b8d1ed;border-radius:11px;background:#fff;color:#17345f;font-size:13px}.field-help{font-size:11px;color:#526d91}.source-detail[hidden],#fuente-live[hidden],#fuente-directo[hidden]{display:none!important}
.config-card{flex:1}.ai-choice-row{display:grid;grid-template-columns:1fr 1.2fr;gap:8px}.ai-feature{display:flex;align-items:center;gap:10px;min-width:0;padding:12px;border:1px solid #9bc8f0;border-radius:14px;background:linear-gradient(145deg,#fff,#e0efff);color:#092e80}.ai-feature strong{display:block;font-size:13px;line-height:1.2}.ai-feature small{display:block;margin-top:5px;color:#254a83;font-size:10px;line-height:1.35}.shield-icon{flex:none;width:54px;height:60px;display:grid;place-items:center;background:linear-gradient(145deg,#0c8dff,#082eaa);clip-path:polygon(50% 0,95% 17%,88% 70%,50% 100%,12% 70%,5% 17%);color:#fff;font-size:30px}.mini-robot{font-size:38px;flex:none}.ai-toggle{position:relative;cursor:pointer}.ai-toggle input{position:absolute;right:13px;top:12px;width:35px;height:19px;opacity:0;z-index:2;cursor:pointer}.ai-toggle i{margin-left:auto;flex:none;width:39px;height:22px;border-radius:20px;background:#9bb5d4;box-shadow:inset 0 1px 3px #456}.ai-toggle i:after{content:"";display:block;width:18px;height:18px;margin:2px;border-radius:50%;background:#fff;transition:.2s}.ai-toggle input:checked+i{background:#075de8}.ai-toggle input:checked+i:after{transform:translateX(17px)}.mary-settings-row{display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:12px;padding:11px;border:1px solid #a7c9ee;border-radius:15px;background:#e8f3ff}.mary-settings-row .field{font-weight:800}.mary-legal-row{margin-top:10px;padding:9px 11px;border-radius:11px;background:#edf6ff;border:1px solid #c2dcf6;color:#234675;font-size:10px}.mary-legal-row label{display:flex;gap:7px;align-items:center;font-weight:800}.mary-legal-row small{display:block;margin:5px 0 0 21px;color:#5c7190}.mary-analyze-button{width:100%;margin-top:12px;min-height:76px;border:2px solid #5ce8ff;border-radius:22px;background:linear-gradient(100deg,#087cff,#0738c6 65%,#061d83);box-shadow:0 6px 17px #005bdb88,inset 0 1px 0 #9cefff;color:#fff;font-size:clamp(19px,2vw,29px);font-weight:950;text-shadow:0 2px 5px #001e75;display:flex;align-items:center;justify-content:center;gap:15px}.mary-analyze-button span{font-size:45px}.mary-analyze-button b{font-size:32px}.mary-analyze-button:disabled{opacity:.65}.mary-hint{margin:10px 3px 0;color:#174181;font-size:12px;font-weight:800}.output{margin-top:8px;color:#b32222;font-size:12px;font-weight:800}.output:not(.visible){display:none}.output.visible{display:block}
.mary-results-card{display:flex;flex-direction:column;min-height:100%;padding:13px}.results-heading{display:flex;align-items:center;gap:10px;padding:9px 12px;border-radius:15px;background:linear-gradient(90deg,#075de2,#061f91);color:#fff;box-shadow:0 3px 10px #003b9c66}.results-heading>span{display:grid;place-items:center;width:38px;height:38px;border-radius:50%;background:#fff;color:#0754d2;font-size:23px}.results-heading strong{font-size:clamp(15px,1.6vw,21px);flex:1}.results-heading label{display:flex;align-items:center;gap:5px;padding:8px 10px;border-radius:12px;background:#eaf5ff;color:#07328b;font-size:12px;font-weight:900;white-space:nowrap}.clip-results{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:10px;margin-top:12px}.clip-result-item{min-width:0;padding:7px;border:1px solid #9cc9f3;border-radius:13px;background:#eaf4ff;box-shadow:0 3px 9px #164b8b22}.clip-result-item video{width:100%;height:clamp(100px,13vw,170px);aspect-ratio:16/9;object-fit:cover;background:#071a40;border-radius:9px}.clip-result-detail{margin:5px 2px;color:#23456f;font-size:10px;line-height:1.4}.clip-result-actions{display:flex;align-items:center;justify-content:space-between;gap:5px;flex-wrap:wrap}.clip-result-actions label{font-size:10px;color:#143e85;font-weight:800}.download-link{display:block;text-align:center;flex:1;padding:7px 5px;border:1px solid #76baff;border-radius:9px;background:linear-gradient(180deg,#fff,#cce5ff);color:#0641b6;text-decoration:none;font-size:12px;font-weight:950}.results-toolbar{display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap;margin-top:10px;padding:10px;border:1px solid #a6cdf2;border-radius:12px;background:#e8f3ff;color:#173763}.results-toolbar[hidden]{display:none}.results-toolbar label{font-size:11px;font-weight:800}.results-empty{margin:auto;padding:35px 12px;text-align:center;color:#496991;font-size:13px;font-weight:700}.clip-results:not(:empty)+.results-empty{display:none}.download-all-button{width:85%;align-self:center;margin-top:auto;padding:13px 10px;border:1px solid #66e8ff;border-radius:28px;background:linear-gradient(90deg,#075de8,#061f9e);color:#fff;font-size:16px;font-weight:950;box-shadow:0 4px 12px #0754d877}.bottom-tip{display:flex;align-items:center;gap:12px;margin-top:12px;padding:12px 22px;border:1px solid #3dbeff;border-radius:25px;background:linear-gradient(90deg,#06184c,#062d86,#06184c);box-shadow:0 4px 18px #001443}.bottom-tip>span{font-size:32px}.bottom-tip p{flex:1;margin:0;color:#fff;font-size:13px;font-weight:800}.bottom-tip p b{color:#ffdf42}.bottom-tip button{padding:11px 20px;border:1px solid #74eaff;border-radius:28px;background:linear-gradient(90deg,#087aff,#082eae);color:white;font-weight:900;white-space:nowrap}.site-footer{margin-left:210px;text-align:center;color:#a8c9f7;padding:10px;background:#041239}
@media(max-width:1050px){.mary-hero{padding-left:230px;grid-template-columns:1fr 180px}.hero-robot{left:8px;transform:scale(.85);transform-origin:bottom left}.mary-work-grid{grid-template-columns:1fr}.mary-results-card{min-height:350px}.clip-result-item video{height:180px}}
@media(max-width:760px){.site-header{position:relative;width:100%;height:auto;inset:auto;overflow:visible}.header-inner{height:auto;padding:10px 13px;flex-direction:row;align-items:center;gap:10px}.brand{font-size:23px;margin:0}.brand-mark{width:39px;height:39px}.brand small{font-size:10px}.main-nav{display:none;position:absolute;top:62px;left:10px;right:10px;width:auto;padding:9px;background:#071a49;border:1px solid #245ba0;border-radius:14px;flex-direction:column;z-index:200}.main-nav.open{display:flex}.mobile-toggle{display:block;margin-left:auto;border:1px solid #3d9de9;border-radius:10px;padding:9px 12px;background:#103b85;color:#fff}.faith-side{display:none}.page{margin:0;padding:10px 10px 15px}.site-footer{margin:0}.mary-hero{min-height:185px;padding:22px 15px 18px 145px;grid-template-columns:1fr;border-radius:18px}.hero-robot{left:-22px;bottom:-18px;transform:scale(.65);transform-origin:bottom left;opacity:.95}.hero-welcome{font-size:clamp(25px,6vw,39px)}.mary-hero h1{font-size:clamp(20px,5vw,34px);padding:7px 10px}.mary-hero .hero-subtitle{font-size:12px}.hero-side-note{display:none}.free-tag{top:7px;right:55px;padding:5px 8px;font-size:9px}.user-tag{right:8px;top:7px;width:35px;height:35px;font-size:20px}.work-area{margin-top:10px}.mary-step-card,.mary-results-card{padding:10px;border-radius:16px}.step-title b{width:38px;height:38px;font-size:23px}.step-title span{font-size:14px;padding:8px 12px}.source-tiles{gap:6px}.source-tile{min-height:118px;padding:8px 3px}.source-symbol{height:47px;font-size:39px}.film-symbol{width:58px;font-size:25px;border-width:6px}.platforms-symbol i{width:34px;height:32px;font-size:22px}.source-tile strong{font-size:11px}.source-tile small{font-size:9px}.live-chip{font-size:7px;padding:3px}.ai-choice-row{grid-template-columns:1fr}.ai-feature{padding:9px}.shield-icon{width:43px;height:49px}.mary-settings-row{grid-template-columns:1fr 1fr;padding:8px}.mary-settings-row .field{font-size:11px;padding:9px 7px}.mary-legal-row{font-size:9px}.mary-analyze-button{min-height:58px;font-size:17px;gap:7px}.mary-analyze-button span{font-size:31px}.mary-analyze-button b{font-size:22px}.results-heading{gap:6px;padding:7px}.results-heading strong{font-size:14px}.results-heading label{font-size:9px;padding:6px}.clip-results{gap:7px}.clip-result-item{padding:5px}.clip-result-item video{height:120px}.download-link{font-size:10px}.download-all-button{width:100%;font-size:13px}.bottom-tip{padding:9px;gap:7px}.bottom-tip>span{font-size:23px}.bottom-tip p{font-size:10px}.bottom-tip button{padding:8px 10px;font-size:10px}}
@media(max-width:390px){.mary-settings-row{grid-template-columns:1fr}.source-tile{min-height:105px}.clip-result-item video{height:100px}.hero-robot{opacity:.5}}


/* MARY: MEJORA DE PANTALLA PC Y CELULAR */
html, body {
    width: 100%;
    min-height: 100%;
    overflow-x: hidden;
}
body {
    margin: 0;
}
.page {
    width: calc(100% - 210px);
    box-sizing: border-box;
    padding: 20px clamp(16px, 2.2vw, 36px) 28px;
}
.mary-work-grid {
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: 20px;
}
.mary-results-card {
    min-width: 0;
}
.clip-results {
    grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
    align-items: start;
}
.clip-result-item {
    min-width: 0;
}
.clip-result-item video {
    display: block;
    width: 100%;
    height: auto;
    max-height: 72vh;
    object-fit: contain;
    background: #071a40;
}
@media(max-width:1050px) {
    .mary-work-grid {
        grid-template-columns: minmax(0, 1fr);
    }
    .mary-results-card {
        min-height: 0;
    }
}
@media(max-width:760px) {
    .page {
        width: 100%;
        padding: 12px 12px 24px;
    }
    .mary-work-grid {
        gap: 12px;
    }
    .clip-results {
        grid-template-columns: minmax(0, 1fr);
    }
    .clip-result-item video {
        width: 100%;
        height: auto;
        max-height: 72vh;
        object-fit: contain;
    }
}</style>
<link rel="manifest" href="/manifest.json">
<link rel="icon" type="image/png" href="/icons/mary-192.png">
<link rel="apple-touch-icon" href="/icons/mary-192.png">
<meta name="apple-mobile-web-app-capable" content="yes">
<meta name="apple-mobile-web-app-title" content="MARY">
<meta name="apple-mobile-web-app-status-bar-style" content="black-translucent">
</head>
<body>
<header class="site-header">
  <div class="header-inner">
    <a class="brand" href="#inicio"><span class="brand-mark">▶</span><span>MARY<small>Mi espacio creativo</small></span></a>
    <nav class="main-nav" id="mainNav">
      <a class="current" href="#area-herramienta">⌂　Inicio</a>
      <span class="menu-static">◷　Maciel</span>
      <span class="menu-static">▱　Julianny</span>
      <span class="menu-static">⚙　Configuración</span>
      <span class="menu-static">ⓘ　Ayuda</span>
    </nav>
    <button class="mobile-toggle" type="button" aria-label="Abrir menú" onclick="document.getElementById('mainNav').classList.toggle('open')">☰</button>
    <div class="faith-side"><div class="cross">✝</div><strong>Este proyecto<br>está en las manos<br><em>de Dios</em></strong><span>✧　📖　✧</span></div>
  </div>
</header>

<main class="page" id="inicio">
  <section class="hero mary-hero">
    <div class="hero-copy">
      <span class="hero-welcome">¡Bienvenido a <b>MARY!</b></span>
      <h1>Generador de Clips</h1>
      <p class="hero-subtitle">Convierte tus videos en clips virales con IA</p>
    </div>
    <div class="hero-robot" aria-hidden="true"><div class="robot-head"><div class="robot-face"><i></i><i></i><b></b></div><span class="robot-ear left"></span><span class="robot-ear right"></span></div><div class="robot-body"><span>▶</span></div><span class="robot-hand">👍</span></div>
    <div class="hero-side-note">Tus mejores<br>momentos en<br><b>clips increíbles</b><div class="hero-people"><span>Maciel</span><span>Julianny</span></div></div>
    <div class="free-tag">👑 Versión Gratuita</div><div class="user-tag">●</div>
  </section>

  <section class="work-area" id="area-herramienta">
    <section class="tool-panel visible" id="panel-clips">
      <div class="mary-work-grid">
        <div class="mary-left-column">
          <section class="mary-step-card">
            <div class="step-title"><b>1</b><span>Ingresa tu video o enlace</span></div>
            <div class="source-mode-state" hidden aria-hidden="true">
              <input type="radio" name="fuenteClip" value="subir" checked>
              <input type="radio" name="fuenteClip" value="directo">
            </div>
            <div class="source-tiles">
              <button class="source-tile" type="button" onclick="seleccionarFuenteMary('subir')"><span class="source-symbol film-symbol">▶</span><strong>Seleccionar Video</strong><small>(Archivo de tu PC)</small></button>
              <button class="source-tile" type="button" onclick="seleccionarFuenteMary('directo')"><span class="source-symbol platforms-symbol"><i>▶</i><i>♪</i></span><strong>Pegar Enlace</strong><small>YouTube, TikTok y Facebook</small><span class="live-chip">● EN DIRECTO　 LIVE</span></button>
            </div>
            <div id="fuente-subir" class="source-detail"><label class="field-label" for="archivoClip">Selecciona uno o varios videos</label><input class="field" id="archivoClip" type="file" multiple accept="video/mp4,video/quicktime,video/webm,video/x-matroska,video/x-msvideo"></div>
            <div id="fuente-directo" class="source-detail" hidden><label class="field-label" for="plataformaClip">Plataforma</label><select class="field" id="plataformaClip"><option value="youtube">YouTube</option><option value="tiktok">TikTok</option><option value="facebook">Facebook</option><option value="otro">Otro enlace compatible</option></select><label class="field-label" for="enlaceClip">Pega el enlace del video</label><input class="field" id="enlaceClip" type="url" placeholder="Pega aquí tu enlace de YouTube, TikTok o Facebook"><p class="field-help">Solo se procesan enlaces accesibles y cuyo uso tengas autorizado.</p></div>
            <div id="fuente-live" hidden class="source-detail"><label class="field-label" for="enlaceLive">Enlace de la transmisión LIVE</label><input class="field" id="enlaceLive" type="url" placeholder="https://..."><label class="field-label" for="minutosLive">Tiempo de captura</label><select class="field" id="minutosLive"><option value="1">1 minuto</option><option value="5" selected>5 minutos</option><option value="10">10 minutos</option></select><button class="primary-button" type="button" id="botonLive" onclick="iniciarCapturaLive()">Iniciar captura LIVE</button><div id="estadoLive" class="panel-note">La disponibilidad depende de la plataforma.</div></div>
          </section>

          <section class="mary-step-card config-card">
            <div class="step-title"><b>2</b><span>Configura el análisis</span></div>
            <div class="ai-choice-row">
              <div class="ai-feature"><span class="shield-icon">©</span><div><strong>Uso responsable</strong><small>Utiliza videos propios o con permiso de sus titulares.</small></div></div>
              <label class="ai-feature ai-toggle"><span class="mini-robot">🤖</span><div><strong>Deja que la IA elija los mejores momentos</strong><small>Detecta escenas emocionantes, divertidas o sorprendentes.</small></div><input type="checkbox" id="iaMaryToggle" checked onchange="document.getElementById('modoCorteClip').value=this.checked?'automatico':'manual';cambiarModoCorteClip()"><i></i></label>
            </div>
            <div class="mary-settings-row">
              <div><label class="field-label" for="cantidadClips">¿Cuántos clips quieres?</label><select class="field" id="cantidadClips"><option value="1">1 clip</option><option value="3" selected>3 clips</option><option value="5">5 clips</option><option value="10">10 clips</option><option value="15">15 clips</option><option value="20">20 clips</option></select></div>
              <div><label class="field-label" for="duracionClip">Duración de cada clip</label><select class="field" id="duracionClip"><option value="15">15 segundos</option><option value="30" selected>30 segundos</option><option value="45">45 segundos</option><option value="60">1 minuto</option><option value="90">1 minuto 30 segundos</option><option value="120">2 minutos</option><option value="180">3 minutos</option><option value="300">5 minutos</option><option value="600">10 minutos</option></select></div>
            </div>
            <div class="mary-legal-row"><label><input type="checkbox" id="clipAutorizado"> Confirmo que soy dueño del video o tengo permiso para editarlo y publicarlo.</label><small>La IA no puede garantizar que un video esté libre de derechos de autor o reclamaciones.</small></div>
            <div id="maximoClips" class="panel-note" hidden>La IA buscará los mejores momentos.</div>
            <div id="modoCorteContenedor" hidden><select id="modoCorteClip"><option value="automatico" selected>Automático</option><option value="manual">Manual</option></select><select id="estiloCorteClip"><option value="mezcla" selected>Mezcla</option><option value="gracioso">Gracioso</option><option value="emocionante">Emocionante</option><option value="sorpresa">Sorpresa</option></select><div id="estiloCorteContenedor"><select id="estiloCorteClipExtra"><option value="mezcla">Mezcla</option></select></div><div id="inicioClipContenedor" hidden><input id="inicioClip" type="number" min="0" value="0"></div><select id="formatoClip"><option value="9:16" selected>Vertical 9:16</option><option value="1:1">Cuadrado 1:1</option><option value="16:9">Horizontal 16:9</option></select><select id="calidadClip"><option value="normal" selected>Normal · 720p</option><option value="alta">Alta calidad - 1080p</option><option value="ultra">Ultra HD - 4K (2160p)</option></select></div>
            <video id="videoAnalisisClip" hidden muted playsinline preload="metadata"></video>
            <div id="clipAviso" class="output" role="status" aria-live="polite"></div>
            <button class="mary-analyze-button" id="botonClip" onclick="prepararClip()"><span>⌕</span> Analizar y Extraer Clips <b>➜</b></button>
            <p class="mary-hint">ⓘ　La IA encontrará los momentos más emocionantes de tu video.</p>
          </section>
        </div>

        <section class="mary-results-card">
          <div class="results-heading"><span>▶</span><strong>Tus Clips Extraídos</strong><label><input type="checkbox" id="seleccionarTodosClips" onchange="seleccionarTodosResultados(this.checked)"> Seleccionar Todo</label></div>
          <div id="resultadosClips" class="clip-results"></div>
          <div class="results-toolbar" id="resultsToolbar" hidden><label><input type="checkbox" onchange="seleccionarTodosResultados(this.checked)"> Seleccionar todos los clips</label><button class="secondary-button" type="button" onclick="descargarSeleccionados()">Descargar seleccionados</button></div>
          <button class="download-all-button" type="button" onclick="descargarTodosLosClips()">⬇　Descargar Todos los Clips</button>
          <p class="results-empty" id="resultsEmpty">Tus clips aparecerán aquí cuando termine el análisis.</p>
        </section>
      </div>
    </section>
  </section>
  <div class="bottom-tip"><span>💡</span><p><b>Consejo:</b> Activa la opción de IA para que MARY elija automáticamente los mejores momentos.</p><button type="button" onclick="document.getElementById('archivoClip').click()">⭐ ¡Empieza ahora!</button></div>
</main>
<footer class="site-footer" id="ayuda">MARY · Este proyecto está en las manos de Dios</footer>

<script>
function irA(id){document.getElementById(id).scrollIntoView({behavior:'smooth'});document.getElementById('mainNav').classList.remove('open')}
function abrirHerramienta(nombre){
  cerrarPanel();
  const panel=document.getElementById('panel-'+nombre);
  if(panel)panel.classList.add('visible');
  irA('area-herramienta');
}
function cerrarPanel(){document.querySelectorAll('.tool-panel').forEach(p=>p.classList.remove('visible'))}
let urlAnalisisClip=null;
let duracionDetectadaClip=null;
function cambiarFuenteClip(){
  const val=document.querySelector('input[name="fuenteClip"]:checked').value;
  document.getElementById('fuente-subir').hidden=val!=='subir';
  document.getElementById('fuente-directo').hidden=!(val==='directo'||val==='repeticion');
  document.getElementById('fuente-live').hidden=val!=='live';
  if(val==='live'){
    document.getElementById('maximoClips').textContent='Configura el enlace y la duracion de la captura LIVE.';
    return;
  }
  analizarFuenteClip();
}
function analizarFuenteClip(){
  const video=document.getElementById('videoAnalisisClip');
  const fuente=document.querySelector('input[name="fuenteClip"]:checked').value;
  if(fuente==='live'){return;}
  duracionDetectadaClip=null;
  document.getElementById('maximoClips').textContent='Calculando la duración del video...';
  if(urlAnalisisClip && urlAnalisisClip.startsWith('blob:')) URL.revokeObjectURL(urlAnalisisClip);
  urlAnalisisClip=null;
  if(fuente==='subir'){
    const archivo=document.getElementById('archivoClip').files[0];
    if(!archivo){document.getElementById('maximoClips').textContent='Selecciona un video para calcular cuántos clips completos puedes crear.';return;}
    urlAnalisisClip=URL.createObjectURL(archivo);
    video.src=urlAnalisisClip;
  }else{
    const url=document.getElementById('enlaceClip').value.trim();
    if(!url){document.getElementById('maximoClips').textContent='Pega un enlace directo de video para calcular la cantidad disponible.';return;}
    video.src=url;
  }
  video.load();
}
function cambiarModoCorteClip(){
  const automatico=document.getElementById('modoCorteClip').value==='automatico';
  document.getElementById('estiloCorteContenedor').hidden=!automatico;
  document.getElementById('inicioClipContenedor').hidden=automatico;
  const info=document.getElementById('maximoClips');
  if(automatico) info.textContent='MARY buscará los mejores momentos según el estilo elegido: humor, emoción, sorpresa o mezcla.';
  else actualizarMaximoClips();
}
function actualizarMaximoClips(){
  const info=document.getElementById('maximoClips');
  const cantidad=document.getElementById('cantidadClips');
  if(document.getElementById('modoCorteClip').value==='automatico'){
    info.textContent='La IA analizará el video y buscará hasta '+cantidad.value+' momentos de '+document.getElementById('duracionClip').value+' segundos. Máximo: 20 clips por video y proceso.';
    cantidad.max='20';return;
  }
  if(!Number.isFinite(duracionDetectadaClip)||duracionDetectadaClip<=0){
    info.textContent='La duración se comprobará en el servidor al procesar. Máximo: 20 clips por video y proceso.';
    cantidad.max='20';return;
  }
  const inicio=Math.max(0,Number(document.getElementById('inicioClip').value)||0);
  const clipDuracion=Number(document.getElementById('duracionClip').value)||30;
  const posibles=Math.max(0,Math.floor((duracionDetectadaClip-inicio)/clipDuracion));
  const limite=Math.min(20,posibles);
  cantidad.max=String(Math.max(1,limite));
  if(Number(cantidad.value)>limite && limite>0) cantidad.value=String(limite);
  info.textContent='Duración detectada: '+Math.floor(duracionDetectadaClip)+' s. Puedes crear hasta '+posibles+' clips completos de '+clipDuracion+' s (máximo 20 por proceso).';
  if(posibles===0) info.textContent='No hay espacio suficiente desde ese segundo para un clip completo de '+clipDuracion+' s.';
}
document.getElementById('videoAnalisisClip').addEventListener('loadedmetadata',()=>{duracionDetectadaClip=document.getElementById('videoAnalisisClip').duration;actualizarMaximoClips()});
document.getElementById('videoAnalisisClip').addEventListener('error',()=>{duracionDetectadaClip=null;document.getElementById('maximoClips').textContent='No se pudo leer la duración desde el navegador. El servidor comprobará el enlace al procesarlo.'});
document.getElementById('archivoClip').addEventListener('change',analizarFuenteClip);

function seleccionarFuenteMary(tipo){
  const selector=document.querySelector('input[name="fuenteClip"][value="'+tipo+'"]');
  if(!selector){console.error('No se encontró el modo de entrada:',tipo);return;}
  selector.checked=true;
  cambiarFuenteClip();
  if(tipo==='subir'){
    const entrada=document.getElementById('archivoClip');
    entrada.click();
  }
  if(tipo==='directo'){
    const campo=document.getElementById('enlaceClip');
    campo.focus();
    campo.scrollIntoView({behavior:'smooth',block:'center'});
  }
}

document.getElementById('enlaceClip').addEventListener('change',analizarFuenteClip);
document.getElementById('duracionClip').addEventListener('change',actualizarMaximoClips);
document.getElementById('inicioClip').addEventListener('input',actualizarMaximoClips);

async function iniciarCapturaLive(){
  const url=document.getElementById('enlaceLive').value.trim();
  const minutos=Number(document.getElementById('minutosLive').value);
  const estado=document.getElementById('estadoLive');
  const boton=document.getElementById('botonLive');

  if(!document.getElementById('clipAutorizado').checked){
    estado.textContent='Confirma primero que tienes permiso para grabar y editar esta transmision.';
    return;
  }
  if(!url){
    estado.textContent='Pega el enlace de la transmision LIVE.';
    return;
  }

  boton.disabled=true;
  estado.textContent='MARY esta preparando la captura...';

  try{
    const respuesta=await fetch('/live/iniciar',{
      method:'POST',
      headers:{'Content-Type':'application/json'},
      body:JSON.stringify({url:url,minutos:minutos,autorizado:true})
    });
    const resultado=await respuesta.json();
    if(!respuesta.ok) throw new Error(resultado.error||'No se pudo iniciar la captura.');

    estado.textContent='Captura iniciada. MARY esta esperando la grabacion...';
    await vigilarCapturaLive(resultado.id);
  }catch(error){
    estado.textContent='Error en LIVE: '+error.message;
  }finally{
    boton.disabled=false;
    boton.textContent='Iniciar captura LIVE';
  }
}

async function vigilarCapturaLive(id){
  const estado=document.getElementById('estadoLive');

  for(let intento=0;intento<250;intento++){
    await new Promise(resolve=>setTimeout(resolve,3000));

    const respuesta=await fetch('/live/estado/'+encodeURIComponent(id));
    const resultado=await respuesta.json();
    if(!respuesta.ok) throw new Error(resultado.error||'No se pudo consultar la captura.');

    if(resultado.estado==='error') throw new Error(resultado.error||'La captura LIVE fallo.');
    if(resultado.estado==='grabando'){
      estado.textContent='MARY esta grabando la transmision. Espera a que termine...';
    }else{
      estado.textContent='MARY esta preparando el archivo de video...';
    }

    if(resultado.estado==='listo'){
      const descarga=await fetch('/live/descargar/'+encodeURIComponent(id));
      if(!descarga.ok) throw new Error('No se pudo descargar la grabacion terminada.');

      const blob=await descarga.blob();
      if(!blob.size) throw new Error('La grabacion esta vacia.');

      const archivo=new File([blob],'mary-live-'+id+'.mp4',{type:'video/mp4'});
      const transferencia=new DataTransfer();
      transferencia.items.add(archivo);
      document.getElementById('archivoClip').files=transferencia.files;

      document.querySelector('input[name="fuenteClip"][value="subir"]').checked=true;
      cambiarFuenteClip();

      estado.textContent='Captura terminada. MARY esta enviando el video al extractor de clips...';
      await prepararClip();
      return;
    }
  }

  throw new Error('La captura tardo demasiado. Comprueba el estado de la transmision e intenta nuevamente.');
}
async function prepararClip(){
  const fuente=document.querySelector('input[name="fuenteClip"]:checked').value;
  const aviso=document.getElementById('clipAviso');
  const boton=document.getElementById('botonClip');
  const seleccion=document.getElementById('modoCorteClip').value;
  const automatico=seleccion==='automatico';
  const archivos=fuente==='subir'?Array.from(document.getElementById('archivoClip').files):[];
  aviso.classList.add('visible');
  if(!document.getElementById('clipAutorizado').checked){aviso.textContent='Confirma que eres dueño del video o tienes permiso para editarlo y publicarlo.';return;}
  if(fuente==='subir' && archivos.length===0){aviso.textContent='Selecciona al menos un video antes de continuar.';return;}
  if(fuente!=='subir' && fuente!=='live' && !document.getElementById('enlaceClip').value.trim()){aviso.textContent='Pega el enlace del video.';return;}
  if(fuente==='live'){aviso.textContent='Usa primero el botón de captura LIVE.';return;}

  const inicio=document.getElementById('inicioClip').value||'0';
  const duracion=document.getElementById('duracionClip').value;
  const cantidad=document.getElementById('cantidadClips').value||'1';
  const formato=document.getElementById('formatoClip').value;
  if(!Number.isInteger(Number(cantidad))||Number(cantidad)<1||Number(cantidad)>20){aviso.textContent='Elige entre 1 y 20 clips por video.';return;}

  const resultados=document.getElementById('resultadosClips');
  const toolbar=document.getElementById('resultsToolbar');
  resultados.innerHTML='';
  toolbar.hidden=true;
  const fuentes=fuente==='subir'?archivos:[null];
  let totalCreados=0;
  boton.disabled=true;
  try{
    for(let indiceFuente=0;indiceFuente<fuentes.length;indiceFuente++){
      const datos=new FormData();
      datos.append('modo',fuente);datos.append('seleccion',seleccion);datos.append('estilo',document.getElementById('estiloCorteClip').value);datos.append('inicio',inicio);datos.append('duracion',duracion);datos.append('cantidad',cantidad);datos.append('formato',formato);datos.append('calidad',document.getElementById('calidadClip').value);datos.append('autorizado','true');
      if(fuente==='subir') datos.append('video',fuentes[indiceFuente]);
      else datos.append('url',document.getElementById('enlaceClip').value.trim());

      const nombreFuente=fuente==='subir'?fuentes[indiceFuente].name:'Video del enlace';
      boton.textContent='Analizando video '+(indiceFuente+1)+' de '+fuentes.length+'...';
      aviso.textContent=(automatico?'MARY está analizando los mejores momentos de ':'MARY está preparando ')+nombreFuente+'. No cierres esta página.';
      const respuesta=await fetch('/clips/subir',{method:'POST',body:datos});
      const resultado=await respuesta.json();
      if(!respuesta.ok) throw new Error(nombreFuente+': '+(resultado.detail||resultado.error||'No se pudo procesar el video.'));

      totalCreados+=resultado.clipsCreados||0;
      resultado.archivos.forEach((archivo,indice)=>{
        document.getElementById('resultsEmpty').hidden=true;
        const item=document.createElement('article');item.className='clip-result-item';
        const video=document.createElement('video');video.controls=true;video.playsInline=true;video.preload='metadata';video.src=archivo.downloadUrl;
        const detalle=document.createElement('div');detalle.className='clip-result-detail';
        const momento=resultado.momentos&&resultado.momentos[indice];
        detalle.textContent=nombreFuente+' · Clip '+(indice+1)+(momento?' · '+momento.categoria+' · '+momento.inicioTexto+' · potencial orientativo '+momento.potencial+'/100':'');
        const acciones=document.createElement('div');acciones.className='clip-result-actions';
        const label=document.createElement('label');const check=document.createElement('input');check.type='checkbox';check.className='clip-select';check.dataset.url=archivo.downloadUrl;check.addEventListener('change',()=>{const all=Array.from(document.querySelectorAll('.clip-select'));document.getElementById('seleccionarTodosClips').checked=all.length>0&&all.every(x=>x.checked)});check.dataset.url=archivo.downloadUrl;check.dataset.name=archivo.fileName;label.append(check,document.createTextNode(' Seleccionar'));
        const link=document.createElement('a');link.href=archivo.downloadUrl;link.download=archivo.fileName;link.className='download-link';link.textContent='⬇ Descargar MP4';
        acciones.append(label,link);item.append(video,detalle,acciones);resultados.appendChild(item);
      });
    }
    aviso.textContent='';
    toolbar.hidden=totalCreados===0;
  }catch(error){
    aviso.textContent='No se pudo completar todo el proceso: '+error.message+' Los clips que ya se crearon permanecen disponibles.';
    toolbar.hidden=resultados.children.length===0;
  }finally{
    boton.disabled=false;boton.textContent='✂️ Analizar y extraer clips';
  }
}
function seleccionarTodosResultados(marcado){
  document.querySelectorAll('.clip-select').forEach(c=>c.checked=marcado);
  const principal=document.getElementById('seleccionarTodosClips');if(principal)principal.checked=marcado;
}
function descargarTodosLosClips(){
  const todos=Array.from(document.querySelectorAll(".clip-select"));
  if(!todos.length){alert("Primero analiza un video para crear clips.");return;}
  seleccionarTodosResultados(true);
  descargarSeleccionados();
}
function descargarSeleccionados(){
  const seleccionados=Array.from(document.querySelectorAll('.clip-select:checked'));
  if(!seleccionados.length){alert('Selecciona al menos un clip.');return;}
  seleccionados.forEach((c,i)=>setTimeout(()=>{
    const a=document.createElement('a');a.href=c.dataset.url;a.download=c.dataset.name||'MARY-clip.mp4';document.body.appendChild(a);a.click();a.remove();
  },i*350));
}
document.getElementById('duracionClip').addEventListener('change',actualizarMaximoClips);
document.getElementById('cantidadClips').addEventListener('input',actualizarMaximoClips);
cambiarModoCorteClip();
function mostrarBusquedaImagenes(){
 const bloque=document.getElementById('bloque-busqueda-imagenes');
 bloque.scrollIntoView({behavior:'smooth',block:'center'});
 document.getElementById('buscarImagen').focus();
}
function elegirTipo(tipo){
 const selector=document.getElementById('tipoContenido');
 selector.value=tipo;
 document.getElementById('bloque-generador').scrollIntoView({behavior:'smooth',block:'center'});
 document.getElementById('temaContenido').focus();
}
async function generarContenido(){
 const tipo=document.getElementById('tipoContenido').value;
 let tema=document.getElementById('temaContenido').value.trim();
 const duracion=document.getElementById('duracionContenido').value;
 const voz=document.getElementById('vozContenido').value;
 const out=document.getElementById('resultadoContenido');
 if(!tema){alert('Escribe tu tema o idea primero.');return;}
 if(tipo==='Guion de video con audio') tema+='\nDuración: '+duracion+'. Narración: '+voz+'. Formato vertical 9:16. Incluye escenas, texto en pantalla, narración exacta y sugerencias de música y efectos.';
 if(tipo==='Podcast'||tipo==='Reflexión motivacional'||tipo==='Historia o frutinovela'||tipo==='Guion para TikTok y Facebook') tema+='\nDuración aproximada solicitada: '+duracion+'.';
 out.classList.add('visible');out.textContent='MARY está creando tu contenido...';
 try{
  const texto=await postGenerar(tipo,tema);
  out.textContent=texto;
  agregarBotonCopiar(out,texto);
  guardarCreacion(tipo,texto);
 }catch(e){out.textContent='ERROR: '+e.message;}
}
async function postGenerar(tipo,tema){
 const r=await fetch('/generar',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({tipo,tema})});
 const d=await r.json();if(!r.ok)throw new Error(d.detail||d.error||'Error del servidor');return d.texto||'MARY no devolvió texto.';
}
async function buscarImagenes(){
 const q=document.getElementById('buscarImagen').value.trim();const cont=document.getElementById('resultadosImagenes');
 if(!q){alert('Escribe qué imagen deseas buscar.');return}
 cont.innerHTML='<p class="empty">Buscando imágenes...</p>';
 try{
  const r=await fetch('https://api.openverse.org/v1/images/?q='+encodeURIComponent(q)+'&page_size=12');
  if(!r.ok)throw new Error('El buscador de imágenes respondió con '+r.status);
  const data=await r.json();cont.innerHTML='';
  if(!data.results||!data.results.length){cont.innerHTML='<p class="empty">No encontramos imágenes para esa búsqueda.</p>';return}
  data.results.forEach(item=>{
   const card=document.createElement('article');card.className='image-card';
   const img=document.createElement('img');img.loading='lazy';img.src=item.thumbnail||item.url;img.alt=item.title||'Imagen encontrada';
   const meta=document.createElement('div');meta.className='image-meta';
   const title=document.createElement('strong');title.textContent=item.title||'Imagen sin título';
   const credit=document.createElement('div');credit.textContent='Autor: '+(item.creator||'No indicado')+' · Licencia: '+(item.license||'Revisar');
   const link=document.createElement('a');link.href=item.foreign_landing_url||item.url;link.target='_blank';link.rel='noopener noreferrer';link.textContent='Ver fuente y licencia';
   meta.append(title,credit,link);card.append(img,meta);cont.appendChild(card);
  });
 }catch(e){cont.innerHTML='';const p=document.createElement('p');p.className='empty';p.textContent='No se pudo completar la búsqueda: '+e.message;cont.appendChild(p)}
}
function agregarBotonCopiar(contenedor,texto){const b=document.createElement('button');b.className='secondary-button';b.textContent='Copiar resultado';b.onclick=()=>copiarTexto(texto);contenedor.appendChild(b)}
function cargarBiblioteca(){
 const lista=document.getElementById('lista-creaciones');if(!lista)return;let guardados=[];
 try{guardados=JSON.parse(localStorage.getItem('mary_creaciones')||localStorage.getItem('creadorIA')||'[]')}catch{guardados=[]}
 if(!guardados.length){lista.innerHTML='<p class="empty">Todavía no tienes creaciones guardadas.</p>';return}
 lista.innerHTML='';guardados.forEach((item,indice)=>{
  const div=document.createElement('div');div.className='saved-item';const titulo=document.createElement('strong');titulo.textContent=item.tipo||'Creación';
  const contenido=document.createElement('div');contenido.textContent=item.texto||'';
  const copiar=document.createElement('button');copiar.textContent='Copiar';copiar.onclick=()=>copiarTexto(item.texto||'');
  const borrar=document.createElement('button');borrar.textContent='Eliminar';borrar.onclick=()=>eliminarCreacion(indice);
  div.append(titulo,contenido,copiar,borrar);lista.appendChild(div);
 });
}
function guardarCreacion(tipo,texto){let guardados=[];try{guardados=JSON.parse(localStorage.getItem('mary_creaciones')||'[]')}catch{guardados=[]}guardados.unshift({tipo,texto});guardados=guardados.slice(0,20);localStorage.setItem('mary_creaciones',JSON.stringify(guardados));cargarBiblioteca()}
function eliminarCreacion(indice){let guardados=[];try{guardados=JSON.parse(localStorage.getItem('mary_creaciones')||'[]')}catch{guardados=[]}guardados.splice(indice,1);localStorage.setItem('mary_creaciones',JSON.stringify(guardados));cargarBiblioteca()}
async function copiarTexto(texto){try{await navigator.clipboard.writeText(texto);alert('Texto copiado.')}catch{alert('No se pudo copiar automáticamente. Selecciona el texto y cópialo.')}}

cargarBiblioteca();
function cambiarTema(tema) {
    const temas = {
        azul: ["#06143b","#081d50","#1263ee","#28d7ff","#102451","#f7faff"],
        morado: ["#190b35","#291052","#8139e8","#d6a5ff","#28134a","#faf7ff"],
        verde: ["#062b25","#08483a","#10a878","#65f0c0","#123d32","#f2fff9"],
        rojo: ["#300b19","#501126","#dc3155","#ff9aaa","#48152a","#fff7f9"],
        dorado: ["#30200a","#513713","#c58b22","#ffe08a","#493514","#fffaf0"],
        negro: ["#101014","#202027","#555566","#b9b9cc","#242430","#f8f8fb"],
        rosa: ["#350d2a","#571342","#e34c9a","#ffadd9","#4c1839","#fff7fc"],
        cyan: ["#052936","#074454","#08a9c7","#6cecff","#104252","#f2fdff"],
        naranja: ["#351706","#55280b","#e87520","#ffc078","#4b2a14","#fffaf5"],
        violeta: ["#17123c","#282064","#6555ed","#b8b0ff","#29245a","#f8f7ff"]
    };

    const c = temas[tema] || temas.azul;
    const r = document.documentElement;

    ["--navy","--navy2","--blue","--cyan","--ink","--paper"]
        .forEach((v,i) => r.style.setProperty(v,c[i]));

    localStorage.setItem("mary-tema",tema);
}

document.addEventListener("DOMContentLoaded", function () {
    const guardado = localStorage.getItem("mary-tema");
    if (guardado) cambiarTema(guardado);
});
</script>
<script>
if ("serviceWorker" in navigator) {
    window.addEventListener("load", () => {
        navigator.serviceWorker.register("/service-worker.js")
            .catch(error => console.error("MARY PWA:", error));
    });
}
</script>
</body>
</html>
""", "text/html; charset=utf-8"));

app.MapPost("/clips/subir", async (HttpRequest request, IWebHostEnvironment environment) =>
{
    const long maxBytes = 1L * 1024L * 1024L * 1024L * 1024L;
    string? localInputPath = null;
    string? sourceDownloadDirectory = null;
    string? workDirectory = null;
    string? persistentOutputDirectory = null;
    bool keepClipFiles = false;

    try
    {
        var form = await request.ReadFormAsync();
        string mode = string.IsNullOrWhiteSpace(form["modo"].ToString()) ? "subir" : form["modo"].ToString();
        bool authorized = bool.TryParse(form["autorizado"].ToString(), out bool confirmed) && confirmed;
        if (!authorized)
            return Results.BadRequest(new { error = "Confirma que eres dueño del video o tienes autorización para editarlo y publicarlo." });

        bool isRemote = mode == "directo" || mode == "repeticion";
        bool automaticSelection = form["seleccion"].ToString().Equals("automatico", StringComparison.OrdinalIgnoreCase);
        string style = form["estilo"].ToString().ToLowerInvariant();
        if (style is not ("mezcla" or "gracioso" or "emocionante" or "sorpresa")) style = "mezcla";
        string ffmpegInput;
        string extension;

        if (mode == "subir")
        {
            var video = form.Files.GetFile("video");
            if (video is null || video.Length == 0)
                return Results.BadRequest(new { error = "Selecciona un archivo de video." });
            if (video.Length > maxBytes)
                return Results.BadRequest(new { error = "El video supera el límite de 1 TB de esta versión." });

            extension = Path.GetExtension(video.FileName).ToLowerInvariant();
            string[] allowedExtensions = [".mp4", ".mov", ".m4v", ".webm", ".mkv", ".avi"];
            if (!allowedExtensions.Contains(extension))
                return Results.BadRequest(new { error = "Formato no admitido. Usa MP4, MOV, M4V, WEBM, MKV o AVI." });

            string uploadDirectory = Path.Combine(Path.GetTempPath(), "mary-video-work");
            Directory.CreateDirectory(uploadDirectory);
            localInputPath = Path.Combine(uploadDirectory, Guid.NewGuid().ToString("N") + extension);
            await using (var stream = File.Create(localInputPath))
                await video.CopyToAsync(stream);
            ffmpegInput = localInputPath;
        }
        else if (isRemote)
        {
            string rawUrl = form["url"].ToString().Trim();

            if (IsSupportedPlatformVideoUrl(rawUrl))
            {
                sourceDownloadDirectory = Path.Combine(Path.GetTempPath(), "mary-video-work", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(sourceDownloadDirectory);
                var platformDownload = await DownloadPlatformVideoAsync(rawUrl, sourceDownloadDirectory, maxBytes);
                if (platformDownload.Error is not null)
                    return Results.BadRequest(new { error = platformDownload.Error });

                localInputPath = platformDownload.Path!;
                extension = Path.GetExtension(localInputPath).ToLowerInvariant();
                ffmpegInput = localInputPath;
                isRemote = false;
            }
            else
            {
                string? validationError = await ValidateRemoteMediaUrlAsync(rawUrl, "directo");
                if (validationError is not null)
                    return Results.BadRequest(new { error = validationError });

                var mediaUri = new Uri(rawUrl);
                extension = Path.GetExtension(mediaUri.AbsolutePath).ToLowerInvariant();
                if (automaticSelection)
                {
                    if (extension == ".m3u8")
                        return Results.BadRequest(new { error = "El anÃ¡lisis automÃ¡tico necesita un archivo MP4, MOV, WEBM, MKV o AVI. Para HLS usa el modo manual o sube una grabaciÃ³n autorizada." });
                    string remoteWork = Path.Combine(Path.GetTempPath(), "mary-video-work");
                    Directory.CreateDirectory(remoteWork);
                    localInputPath = Path.Combine(remoteWork, Guid.NewGuid().ToString("N") + (string.IsNullOrWhiteSpace(extension) ? ".mp4" : extension));
                    string? downloadError = await DownloadDirectVideoAsync(mediaUri.AbsoluteUri, localInputPath, maxBytes);
                    if (downloadError is not null)
                        return Results.BadRequest(new { error = downloadError });
                    ffmpegInput = localInputPath;
                    isRemote = false;
                }
                else
                {
                    ffmpegInput = mediaUri.AbsoluteUri;
                }
            }
        }        else
        {
            return Results.BadRequest(new { error = "Selecciona subir un video o pegar un enlace directo." });
        }

        if (!double.TryParse(form["inicio"].ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double startSeconds) ||
            startSeconds < 0 || startSeconds > 86400)
            return Results.BadRequest(new { error = "El segundo inicial no es válido." });

        if (!int.TryParse(form["duracion"].ToString(), out int durationSeconds) || durationSeconds < 15 || durationSeconds > 600)
            return Results.BadRequest(new { error = "La duración debe estar entre 15 segundos y 10 minutos." });

        if (!int.TryParse(form["cantidad"].ToString(), out int requestedClips) || requestedClips < 1 || requestedClips > 20)
            return Results.BadRequest(new { error = "Puedes crear entre 1 y 20 clips por proceso." });

        double? mediaDuration = await GetMediaDurationAsync(ffmpegInput, isRemote);
        if (mediaDuration is null || mediaDuration <= 0)
            return Results.BadRequest(new { error = "MARY no pudo detectar la duración. Comprueba que el enlace sea un archivo de video directo y accesible, o prueba con un MP4 descargado." });

        int possibleClips = (int)Math.Floor((mediaDuration.Value - startSeconds + 0.0001) / durationSeconds);
        if (possibleClips < 1)
            return Results.BadRequest(new { error = $"El video dura {Math.Floor(mediaDuration.Value)} segundos. Desde el segundo {startSeconds}, no cabe un clip completo de {durationSeconds} segundos." });
        if (!automaticSelection && requestedClips > possibleClips)
            return Results.BadRequest(new { error = $"Este video permite {possibleClips} clips completos de {durationSeconds} segundos desde el segundo {startSeconds}. Reduce la cantidad solicitada." });

        var selectedMoments = new List<ClipMoment>();
        var clipStarts = new List<double>();
        if (automaticSelection)
        {
            if (localInputPath is null || !File.Exists(localInputPath))
                return Results.BadRequest(new { error = "Para buscar momentos automáticamente, MARY necesita poder leer el archivo de video. Sube el archivo o utiliza un enlace directo descargable." });
            string? groqKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
            string? openRouterKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
            if (string.IsNullOrWhiteSpace(groqKey))
                return Results.Problem(detail: "Falta configurar GROQ_API_KEY. Groq se utiliza para transcribir el audio del video.", statusCode: 500);
            var analysis = await DetectHighlightMomentsAsync(localInputPath, groqKey, openRouterKey, mediaDuration.Value, durationSeconds, requestedClips, style);if (analysis.Error is not null)
                return Results.Problem(detail: analysis.Error, statusCode: 502);
            selectedMoments = analysis.Moments;
            if (selectedMoments.Count == 0)
                return Results.Problem(detail: "La IA no encontró momentos claros para clips de esa duración. Prueba con 15 segundos o selecciona el modo manual.", statusCode: 422);
            clipStarts = selectedMoments.Select(m => m.Start).ToList();
            requestedClips = clipStarts.Count;
        }
        else
        {
            for (int i = 0; i < requestedClips; i++) clipStarts.Add(startSeconds + (i * durationSeconds));
        }

        string aspect = form["formato"].ToString();
string requestedQuality = form["calidad"].ToString();

string quality = requestedQuality.Equals("ultra", StringComparison.OrdinalIgnoreCase)
    ? "ultra"
    : (aspect == "16:9" || requestedQuality.Equals("alta", StringComparison.OrdinalIgnoreCase) ? "alta" : "normal");

int baseResolution = quality == "ultra" ? 2160 : quality == "alta" ? 1080 : 720;
int targetWidth = aspect == "16:9" ? baseResolution * 16 / 9 : baseResolution;
int targetHeight = aspect == "9:16" ? baseResolution * 16 / 9 : baseResolution;

string videoFilter = aspect == "16:9"
    ? $"scale={targetWidth}:{targetHeight}:force_original_aspect_ratio=increase,crop={targetWidth}:{targetHeight}"
    : $"scale={targetWidth}:{targetHeight}:force_original_aspect_ratio=decrease,pad={targetWidth}:{targetHeight}:(ow-iw)/2:(oh-ih)/2";

string videoCrf = quality == "alta" || quality == "ultra" ? "16.6" : "25";
string videoPreset = quality == "ultra" ? "slow" : quality == "alta" ? "medium" : "veryfast";
string audioBitrate = quality == "ultra" ? "320k" : quality == "alta" ? "192k" : "128k";

        string id = Guid.NewGuid().ToString("N");
        string outputRoot = Path.Combine(environment.ContentRootPath, "App_Data", "clips");
        persistentOutputDirectory = Path.Combine(outputRoot, id);
        Directory.CreateDirectory(persistentOutputDirectory);
        workDirectory = Path.Combine(Path.GetTempPath(), "mary-clips", id);
        Directory.CreateDirectory(workDirectory);

        var clipPaths = new List<string>();
        for (int index = 0; index < requestedClips; index++)
        {
            string clipPath = Path.Combine(workDirectory, $"MARY-clip-{index + 1:00}.mp4");
            double clipStart = clipStarts[index];
            var startInfo = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var arguments = new List<string> { "-hide_banner", "-loglevel", "error", "-y" };
            if (isRemote)
                arguments.AddRange(["-protocol_whitelist", "http,https,tcp,tls,crypto,data", "-rw_timeout", "20000000"]);
            arguments.AddRange([
                "-ss", clipStart.ToString("0.###", CultureInfo.InvariantCulture),
                "-i", ffmpegInput,
                "-t", durationSeconds.ToString(CultureInfo.InvariantCulture),
                "-map", "0:v:0", "-map", "0:a:0?",
                "-vf", videoFilter,
                "-c:v", "libx264", "-preset", videoPreset, "-crf", videoCrf,
                "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", audioBitrate,
                "-disposition:a:0", "default",
                "-movflags", "+faststart", clipPath
            ]);
            foreach (string argument in arguments)
                startInfo.ArgumentList.Add(argument);

            using var process = new Process { StartInfo = startInfo };
            try
            {
                if (!process.Start())
                    return Results.Problem(detail: "No se pudo iniciar FFmpeg.", statusCode: 500);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return Results.Problem(detail: "No se encontró FFmpeg. Instálalo y agrégalo al PATH; en Render debe instalarse en el Dockerfile.", statusCode: 503);
            }

            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(300));
            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                return Results.Problem(detail: "El procesamiento superó los 5 minutos. Prueba con un video más corto o crea menos clips.", statusCode: 504);
            }

            string ffmpegError = await errorTask;
            if (process.ExitCode != 0 || !File.Exists(clipPath) || new FileInfo(clipPath).Length == 0)
            {
                Console.WriteLine($"FFmpeg no pudo crear el clip {index + 1}. Código: {process.ExitCode}. {ffmpegError}");
                return Results.Problem(detail: isRemote
                    ? "No se pudo leer el enlace. Usa una URL directa a un archivo compatible (por ejemplo MP4 o MOV) y comprueba que tengas permiso. Las páginas normales de YouTube, TikTok y Facebook no son enlaces directos de archivo."
                    : "No se pudo cortar el video. Comprueba que el archivo esté en buen estado.", statusCode: 422);
            }
            clipPaths.Add(clipPath);
        }

        var downloadableClips = new List<object>();
        for (int index = 0; index < clipPaths.Count; index++)
        {
            string fileName = $"MARY-clip-{index + 1:00}-{quality}.mp4";
            string destinationPath = Path.Combine(persistentOutputDirectory, fileName);
            File.Copy(clipPaths[index], destinationPath, overwrite: true);
            downloadableClips.Add(new
            {
                numero = index + 1,
                fileName,
                downloadUrl = $"/clips/descargar/{id}/{index + 1}"
            });
        }

        keepClipFiles = true;
        return Results.Ok(new
        {
            clipsCreados = requestedClips,
            clips = requestedClips,
            calidad = quality,
            resolucion = $"{targetWidth}x{targetHeight}",
            duracionCadaClip = durationSeconds,
            duracionVideo = Math.Round(mediaDuration.Value, 1),
            clipsDisponibles = possibleClips,
            seleccion = automaticSelection ? "automatico" : "manual",
            momentos = selectedMoments.Select(m => new
            {
                inicio = m.Start,
                fin = m.End,
                inicioTexto = TimeSpan.FromSeconds(m.Start).ToString(@"hh\:mm\:ss"),
                categoria = m.Category,
                motivo = m.Reason,
                potencial = m.Potential
            }).ToList(),
            archivos = downloadableClips
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine("ERROR AL PROCESAR CLIPS: " + ex.Message);
        return Results.Problem(detail: "No se pudo procesar el video: " + ex.Message, statusCode: 500);
    }
    finally
    {
        if (localInputPath is not null && File.Exists(localInputPath))
        {
            try { File.Delete(localInputPath); } catch { }
        }
        if (sourceDownloadDirectory is not null && Directory.Exists(sourceDownloadDirectory))
        {
            try { Directory.Delete(sourceDownloadDirectory, recursive: true); } catch { }
        }        if (workDirectory is not null && Directory.Exists(workDirectory))
        {
            try { Directory.Delete(workDirectory, recursive: true); } catch { }
        }
        if (!keepClipFiles && persistentOutputDirectory is not null && Directory.Exists(persistentOutputDirectory))
        {
            try { Directory.Delete(persistentOutputDirectory, recursive: true); } catch { }
        }
    }
});

app.MapGet("/clips/descargar/{id}/{clipNumber:int}", (string id, int clipNumber, IWebHostEnvironment environment) =>
{
    if (!Guid.TryParseExact(id, "N", out _) || clipNumber < 1 || clipNumber > 20)
        return Results.BadRequest(new { error = "Identificador o número de clip no válido." });

    string fileName = $"MARY-clip-{clipNumber:00}-";
    string directory = Path.Combine(environment.ContentRootPath, "App_Data", "clips", id);
    if (!Directory.Exists(directory))
        return Results.NotFound(new { error = "El clip ya no está disponible. Procésalo nuevamente." });

    string? path = Directory.EnumerateFiles(directory, fileName + "*.mp4", SearchOption.TopDirectoryOnly).FirstOrDefault();
    if (path is null || !File.Exists(path))
        return Results.NotFound(new { error = "El clip solicitado no está disponible. Procésalo nuevamente." });

    return Results.File(path, "video/mp4", Path.GetFileName(path), enableRangeProcessing: true);
});

static async Task<double?> GetMediaDurationAsync(string input, bool isRemote)
{
    var startInfo = new ProcessStartInfo
    {
        FileName = "ffprobe",
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };
    startInfo.ArgumentList.Add("-v"); startInfo.ArgumentList.Add("error");
    if (isRemote)
    {
        startInfo.ArgumentList.Add("-protocol_whitelist");
        startInfo.ArgumentList.Add("http,https,tcp,tls,crypto,data");
        startInfo.ArgumentList.Add("-rw_timeout"); startInfo.ArgumentList.Add("20000000");
    }
    startInfo.ArgumentList.Add("-show_entries"); startInfo.ArgumentList.Add("format=duration");
    startInfo.ArgumentList.Add("-of"); startInfo.ArgumentList.Add("default=noprint_wrappers=1:nokey=1");
    startInfo.ArgumentList.Add(input);

    using var process = new Process { StartInfo = startInfo };
    try
    {
        if (!process.Start()) return null;
        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        await process.WaitForExitAsync(timeout.Token);
        string output = await outputTask;
        _ = await errorTask;
        if (process.ExitCode != 0 || !double.TryParse(output.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double duration))
            return null;
        return duration > 0 && double.IsFinite(duration) ? duration : null;
    }
    catch (Exception ex)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
        Console.WriteLine("FFprobe no pudo obtener la duración: " + ex.Message);
        return null;
    }
}

static async Task<string?> DownloadDirectVideoAsync(string initialUrl, string destinationPath, long maxBytes)
{
    using var handler = new HttpClientHandler { AllowAutoRedirect = false };
    using var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(3) };
    Uri current = new(initialUrl);

    for (int redirect = 0; redirect <= 4; redirect++)
    {
        string? validation = await ValidatePublicHttpUriAsync(current);
        if (validation is not null) return validation;

        using var request = new HttpRequestMessage(HttpMethod.Get, current);
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        if ((int)response.StatusCode is >= 300 and < 400)
        {
            if (redirect == 4 || response.Headers.Location is null)
                return "El enlace tiene demasiadas redirecciones. Pega la URL final directa del archivo de video.";
            current = response.Headers.Location.IsAbsoluteUri ? response.Headers.Location : new Uri(current, response.Headers.Location);
            continue;
        }
        if (!response.IsSuccessStatusCode)
            return $"No se pudo descargar el enlace para analizarlo (HTTP {(int)response.StatusCode}). Comprueba que sea un archivo directo y accesible.";

        long? length = response.Content.Headers.ContentLength;
        if (length.HasValue && length.Value > maxBytes)
            return "El video del enlace supera el límite de 1 TB para el análisis automático.";
        string contentType = response.Content.Headers.ContentType?.MediaType ?? "";
        if (!contentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase) &&
            !contentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
            !contentType.Equals("binary/octet-stream", StringComparison.OrdinalIgnoreCase))
            return "El enlace no devolvió un archivo de video. Usa una URL directa al MP4 o MOV, no la página de una publicación.";

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        await using var input = await response.Content.ReadAsStreamAsync();
        await using var output = File.Create(destinationPath);
        byte[] buffer = new byte[81920];
        long total = 0;
        while (true)
        {
            int read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length));
            if (read == 0) break;
            total += read;
            if (total > maxBytes)
            {
                output.Close();
                try { File.Delete(destinationPath); } catch { }
                return "El video del enlace supera el límite de 1 TB para el análisis automático.";
            }
            await output.WriteAsync(buffer.AsMemory(0, read));
        }
        if (total == 0) return "El enlace devolvió un archivo vacío.";
        return null;
    }
    return "No se pudo acceder al enlace directo.";
}

static bool IsSupportedPlatformVideoUrl(string rawUrl)
{
    if (!Uri.TryCreate(rawUrl, UriKind.Absolute, out var uri)) return false;
    if (uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0 || !uri.IsDefaultPort) return false;

    string host = uri.IdnHost.ToLowerInvariant();
    static bool Matches(string hostName, string domain) =>
        hostName.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
        hostName.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);

    return Matches(host, "youtube.com") ||
           Matches(host, "youtu.be") ||
           Matches(host, "youtube-nocookie.com") ||
           Matches(host, "tiktok.com") ||
           Matches(host, "facebook.com") ||
           Matches(host, "fb.watch");
}

static async Task<(string? Path, string? Error)> DownloadPlatformVideoAsync(string url, string destinationDirectory, long maxBytes)
{
    Directory.CreateDirectory(destinationDirectory);
    var startInfo = new ProcessStartInfo
    {
        FileName = "yt-dlp",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true,
        RedirectStandardError = true
    };

    startInfo.ArgumentList.Add("--no-playlist");
    if (OperatingSystem.IsLinux() &&
        Uri.TryCreate(url, UriKind.Absolute, out var videoUri) &&
        (videoUri.Host == "youtube.com" ||
         videoUri.Host.EndsWith(".youtube.com") ||
         videoUri.Host == "youtu.be" ||
         videoUri.Host == "youtube-nocookie.com" ||
         videoUri.Host.EndsWith(".youtube-nocookie.com")))
    {
        const string cookiesPath = "/etc/secrets/youtube-cookies.txt";
        if (File.Exists(cookiesPath))
        {
            startInfo.ArgumentList.Add("--cookies");
            startInfo.ArgumentList.Add(cookiesPath);
        }
        else
        {
            Console.WriteLine("No se encontrÃ³ el archivo de cookies de YouTube en Render.");
        }
    }
    startInfo.ArgumentList.Add("--no-progress");
    startInfo.ArgumentList.Add("--no-warnings");
    startInfo.ArgumentList.Add("--no-write-info-json");
    startInfo.ArgumentList.Add("--no-write-thumbnail");
    startInfo.ArgumentList.Add("--no-write-subs");
    startInfo.ArgumentList.Add("--no-write-auto-subs");
    // Reintentos para fallos temporales de red y fragmentos de streaming.
    startInfo.ArgumentList.Add("--retries");
    startInfo.ArgumentList.Add("5");
    startInfo.ArgumentList.Add("--fragment-retries");
    startInfo.ArgumentList.Add("5");
    startInfo.ArgumentList.Add("--extractor-retries");
    startInfo.ArgumentList.Add("3");
    startInfo.ArgumentList.Add("--file-access-retries");
    startInfo.ArgumentList.Add("3");
    startInfo.ArgumentList.Add("--socket-timeout");
    startInfo.ArgumentList.Add("45");
    startInfo.ArgumentList.Add("--concurrent-fragments");
    startInfo.ArgumentList.Add("4");
    startInfo.ArgumentList.Add("--max-filesize");
    startInfo.ArgumentList.Add("1099511627776");
    // Prioriza una versión de hasta 720p para reducir el tamaño y el tiempo de descarga.
    // Se conserva el audio integrado del video; el límite general sigue siendo 1 TB.
    startInfo.ArgumentList.Add("--format");
    startInfo.ArgumentList.Add("bestvideo[height<=3840]+bestaudio/best[height<=3840]");
    startInfo.ArgumentList.Add("--merge-output-format");
    startInfo.ArgumentList.Add("mp4");
    startInfo.ArgumentList.Add("--remux-video");
    startInfo.ArgumentList.Add("mp4");
    startInfo.ArgumentList.Add("--output");
    startInfo.ArgumentList.Add(Path.Combine(destinationDirectory, "mary-source.%(ext)s"));
    startInfo.ArgumentList.Add(url);

    using var process = new Process { StartInfo = startInfo };
    try
    {
        if (!process.Start())
            return (null, "MARY no pudo iniciar yt-dlp. Comprueba que estÃ© instalado y disponible en PATH.");

        Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
        Task<string> errorTask = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(20));
        await process.WaitForExitAsync(timeout.Token);
        _ = await outputTask;
        string error = await errorTask;

        if (process.ExitCode != 0)
        {
            Console.WriteLine("yt-dlp: " + error);
            return (null, "No se pudo obtener el video. Comprueba que sea pÃºblico, que el enlace sea correcto y que la plataforma permita acceder a Ã©l.");
        }

        string? downloaded = Directory.GetFiles(destinationDirectory, "mary-source.*")
            .Where(path => !path.EndsWith(".part", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

        if (downloaded is null || !File.Exists(downloaded))
            return (null, "yt-dlp terminÃ³, pero no se encontrÃ³ el archivo de video descargado.");

        var info = new FileInfo(downloaded);
        if (info.Length <= 0)
            return (null, "La plataforma devolviÃ³ un archivo de video vacÃ­o.");
        if (info.Length > maxBytes)
            return (null, "El video supera el lÃ­mite de 1 TB permitido por MARY.");

        string extension = Path.GetExtension(downloaded).ToLowerInvariant();
        if (extension is not (".mp4" or ".mov" or ".m4v" or ".webm" or ".mkv" or ".avi"))
            return (null, "La plataforma entregÃ³ un formato de video no compatible.");

        return (downloaded, null);
    }
    catch (OperationCanceledException)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
        return (null, "La descarga superÃ³ el lÃ­mite de 20 minutos y MARY la cancelÃ³. Comprueba la conexiÃ³n o prueba con un video mÃ¡s corto.");
    }
    catch (Exception ex)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
        Console.WriteLine("Error de yt-dlp: " + ex.Message);
        return (null, "MARY no pudo ejecutar yt-dlp. Verifica que estÃ© instalado y disponible en PATH.");
    }
}
static async Task<string?> ValidatePublicHttpUriAsync(Uri uri)
{
    if (uri.Scheme is not ("http" or "https") || uri.UserInfo.Length > 0)
        return "Para el análisis automático usa enlaces HTTP o HTTPS públicos, sin usuario ni contraseña.";
    if ((uri.Scheme == "http" && uri.Port != 80) || (uri.Scheme == "https" && uri.Port != 443))
        return "El enlace usa un puerto no permitido por seguridad.";
    if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
        return "No se permiten direcciones locales o privadas.";
    try
    {
        IPAddress[] addresses = IPAddress.TryParse(uri.DnsSafeHost, out var literal) ? [literal] : await Dns.GetHostAddressesAsync(uri.DnsSafeHost);
        if (addresses.Length == 0 || addresses.Any(address => !IsPublicInternetAddress(address)))
            return "El servidor del enlace no parece tener una dirección pública.";
    }
    catch
    {
        return "MARY no pudo comprobar el servidor del enlace.";
    }
    return null;
}

static async Task<(List<ClipMoment> Moments, string? Error)> DetectHighlightMomentsAsync(
    string videoPath, string groqKey, string? openRouterKey, double videoDuration, int clipDuration, int desiredCount, string style)
{
    const int chunkSeconds = 600;
    string audioDirectory = Path.Combine(Path.GetTempPath(), "mary-audio-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(audioDirectory);

    try
    {
        var fileInfo = new FileInfo(videoPath);
        if (!fileInfo.Exists || fileInfo.Length == 0)
            return ([], "No se encontró el video para analizar.");
        if (fileInfo.Length > 1L * 1024L * 1024L * 1024L * 1024L)
            return ([], "El video supera el límite de 1 TB para el análisis automático.");

        // Divide el audio en bloques de 10 minutos, mono y comprimidos.
        // Así cada archivo queda muy por debajo del límite de carga de Groq.
        string audioPattern = Path.Combine(audioDirectory, "audio-%03d.mp3");
        var ffmpegStart = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (string argument in new[]
        {
            "-hide_banner", "-loglevel", "error", "-y",
            "-i", videoPath, "-vn", "-ac", "1", "-ar", "16000",
            "-b:a", "32k", "-f", "segment", "-segment_time",
            chunkSeconds.ToString(CultureInfo.InvariantCulture),
            "-reset_timestamps", "1", audioPattern
        })
            ffmpegStart.ArgumentList.Add(argument);

        using (var ffmpeg = new Process { StartInfo = ffmpegStart })
        {
            if (!ffmpeg.Start())
                return ([], "No se pudo iniciar FFmpeg para extraer el audio.");
            Task<string> ffmpegErrorTask = ffmpeg.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(8));
            await ffmpeg.WaitForExitAsync(timeout.Token);
            string ffmpegError = await ffmpegErrorTask;
            if (ffmpeg.ExitCode != 0)
                return ([], "FFmpeg no pudo extraer el audio. Comprueba que el video tenga una pista de sonido. " + ffmpegError);
        }

        string[] audioFiles = Directory.GetFiles(audioDirectory, "audio-*.mp3")
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToArray();
        if (audioFiles.Length == 0)
            return ([], "No se encontró una pista de audio en el video.");

        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        var transcript = new StringBuilder();

        // Transcribir cada bloque con marcas de tiempo y reconstruir el tiempo del video original.
        for (int chunkIndex = 0; chunkIndex < audioFiles.Length; chunkIndex++)
        {
            string audioPath = audioFiles[chunkIndex];
            using var multipart = new MultipartFormDataContent();
            multipart.Add(new StringContent("whisper-large-v3-turbo"), "model");
            multipart.Add(new StringContent("verbose_json"), "response_format");
            // No forzar idioma: Whisper detecta el idioma hablado y evita transcripciones erróneas.
            multipart.Add(new StringContent("segment"), "timestamp_granularities[]");

            var audioStream = File.OpenRead(audioPath);
            var audioContent = new StreamContent(audioStream);
            audioContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue("audio/mpeg");
            multipart.Add(audioContent, "file", Path.GetFileName(audioPath));

            using var transcriptionRequest = new HttpRequestMessage(
                HttpMethod.Post, "https://api.groq.com/openai/v1/audio/transcriptions");
            transcriptionRequest.Headers.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", groqKey);
            transcriptionRequest.Content = multipart;

            using var transcriptionResponse = await client.SendAsync(transcriptionRequest);
            string transcriptionBody = await transcriptionResponse.Content.ReadAsStringAsync();
            if (!transcriptionResponse.IsSuccessStatusCode)
                return ([], $"Groq no pudo transcribir el bloque {chunkIndex + 1} (HTTP {(int)transcriptionResponse.StatusCode}): {transcriptionBody}");

            using var transcriptionJson = JsonDocument.Parse(transcriptionBody);
            if (!transcriptionJson.RootElement.TryGetProperty("segments", out var segments) ||
                segments.ValueKind != JsonValueKind.Array)
                return ([], "Groq recibió el audio, pero no devolvió marcas de tiempo. Inténtalo de nuevo.");

            double offset = chunkIndex * chunkSeconds;
            foreach (var segment in segments.EnumerateArray())
            {
                if (!segment.TryGetProperty("start", out var startElement) ||
                    !segment.TryGetProperty("end", out var endElement) ||
                    !startElement.TryGetDouble(out double localStart) ||
                    !endElement.TryGetDouble(out double localEnd))
                    continue;

                string spokenText = segment.TryGetProperty("text", out var textElement)
                    ? textElement.GetString() ?? ""
                    : "";
                if (string.IsNullOrWhiteSpace(spokenText)) continue;

                double absoluteStart = offset + localStart;
                double absoluteEnd = offset + localEnd;
                transcript.Append('[')
                    .Append(absoluteStart.ToString("0.0", CultureInfo.InvariantCulture))
                    .Append('-')
                    .Append(absoluteEnd.ToString("0.0", CultureInfo.InvariantCulture))
                    .Append("] ")
                    .AppendLine(spokenText.Trim());
            }
        }

        string transcriptText = transcript.ToString();
        if (string.IsNullOrWhiteSpace(transcriptText))
            return ([], "Groq no detectó palabras claras en el audio. Puedes probar el modo manual.");

        string styleInstruction = style switch
        {
            "gracioso" => "Prioriza bromas, chistes, carcajadas descritas en el diálogo, remates cómicos y conversaciones divertidas.",
            "emocionante" => "Prioriza frases emotivas, inspiradoras, tensas o emocionantes y conversaciones memorables.",
            "sorpresa" => "Prioriza revelaciones, giros inesperados expresados en palabras y reacciones que se perciban en el diálogo.",
            _ => "Busca una mezcla de humor, emoción, sorpresa, energía y frases memorables."
        };

        // Divide también la transcripción para no enviar miles de tokens en una sola solicitud.
        // Las marcas de tiempo siguen siendo las del video original.
        var transcriptLines = transcriptText.Split(
            new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var transcriptBatches = new List<string>();
        var batchBuilder = new StringBuilder();

        foreach (string line in transcriptLines)
        {
            if (batchBuilder.Length > 0 && batchBuilder.Length + line.Length + 1 > 3000)
            {
                transcriptBatches.Add(batchBuilder.ToString());
                batchBuilder.Clear();
            }
            batchBuilder.AppendLine(line);
        }
        if (batchBuilder.Length > 0)
            transcriptBatches.Add(batchBuilder.ToString());

        var candidatesList = new List<ClipMoment>();
        string providerErrors = "";

        async Task<(string? Text, string Error)> AskModelAsync(
            string url, string key, string model, string batchPrompt)
        {
            try
            {
                var requestBody = new
                {
                    model,
                    messages = new[]
                    {
                        new { role = "system", content = "Eres MARY. Responde únicamente con el JSON solicitado y no inventes marcas de tiempo." },
                        new { role = "user", content = batchPrompt }
                    },
                    include_reasoning = false,
                    reasoning_effort = "low",
                    max_completion_tokens = 900,
                    temperature = 0.2
                };

                using var request = new HttpRequestMessage(HttpMethod.Post, url);
                request.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
                request.Content = new StringContent(
                    JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

                using var response = await client.SendAsync(request);
                string body = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                    return (null, $"HTTP {(int)response.StatusCode}: {body}");

                using var json = JsonDocument.Parse(body);
                if (!json.RootElement.TryGetProperty("choices", out var choices) ||
                    choices.GetArrayLength() == 0 ||
                    !choices[0].TryGetProperty("message", out var message) ||
                    !message.TryGetProperty("content", out var content))
                    return (null, "El modelo no devolvió contenido válido.");

                string? answer = content.ValueKind == JsonValueKind.String
                    ? content.GetString()
                    : content.ToString();
                return !string.IsNullOrWhiteSpace(answer)
                    ? (answer, "")
                    : (null, "El modelo devolvió una respuesta vacía.");
            }
            catch (Exception ex)
            {
                return (null, ex.Message);
            }
        }

        for (int batchIndex = 0; batchIndex < transcriptBatches.Count; batchIndex++)
        {
            // Pausa entre solicitudes para respetar el límite de tokens por minuto de Groq.
            if (batchIndex > 0)
                await Task.Delay(TimeSpan.FromSeconds(20));

            string batchPrompt = $$"""
Eres MARY, especialista en seleccionar fragmentos atractivos para videos cortos.
Analiza esta parte de una transcripción en español. Las marcas de tiempo corresponden al video original.
Selecciona hasta {{Math.Min(desiredCount, 5)}} momentos, cada uno de exactamente {{clipDuration}} segundos.
{{styleInstruction}}
Elige momentos con un gancho rápido y una recompensa clara: broma, remate, frase fuerte, conversación interesante o revelación.
Evita silencios, esperas, introducciones largas, repeticiones y fragmentos que no se entiendan fuera de contexto.
No inventes diálogos, sucesos ni marcas de tiempo. Usa únicamente los tiempos de esta parte de la transcripción.
El video completo dura {{videoDuration.ToString("0.0", CultureInfo.InvariantCulture)}} segundos.
Devuelve SOLO JSON válido, sin Markdown ni explicaciones, con esta estructura:
{"momentos":[{"inicio":0,"fin":{{clipDuration}},"categoria":"gracioso","motivo":"Explicación breve","potencial":88}]}
"inicio" y "fin" son segundos del video original; "fin" debe ser igual a "inicio" más {{clipDuration}}.
"potencial" es una valoración orientativa de 1 a 100.
No superpongas momentos. Si no hay momentos buenos, devuelve {"momentos":[]}.

TRANSCRIPCIÓN PARCIAL:
{{transcriptBatches[batchIndex]}}
""";

            var analysis = await AskModelAsync(
                "https://api.groq.com/openai/v1/chat/completions",
                groqKey,
                "openai/gpt-oss-20b",
                batchPrompt);

            if (analysis.Text is null && !string.IsNullOrWhiteSpace(openRouterKey))
            {
                Console.WriteLine($"MARY: Groq falló en el bloque {batchIndex + 1}; intentando OpenRouter.");
                var backup = await AskModelAsync(
                    "https://openrouter.ai/api/v1/chat/completions",
                    openRouterKey,
                    "openrouter/free",
                    batchPrompt);
                analysis = backup;
            }

            if (analysis.Text is null)
            {
                providerErrors += $" Bloque {batchIndex + 1}: {analysis.Error}";
                Console.WriteLine($"MARY: no se pudo analizar el bloque {batchIndex + 1}: {analysis.Error}");
                continue;
            }

            try
            {
                string jsonText = analysis.Text.Trim();
                int firstBrace = jsonText.IndexOf('{');
                int lastBrace = jsonText.LastIndexOf('}');
                if (firstBrace < 0 || lastBrace <= firstBrace)
                    throw new JsonException("La IA no devolvió un JSON válido.");

                using var batchJson = JsonDocument.Parse(
                    jsonText.Substring(firstBrace, lastBrace - firstBrace + 1));
                if (!batchJson.RootElement.TryGetProperty("momentos", out var momentArray) ||
                    momentArray.ValueKind != JsonValueKind.Array)
                    throw new JsonException("La IA no devolvió una lista de momentos.");

                foreach (var item in momentArray.EnumerateArray())
                {
                    if (!item.TryGetProperty("inicio", out var startValue) ||
                        !startValue.TryGetDouble(out double start))
                        continue;

                    if (!double.IsFinite(start) || start < 0 || start + clipDuration > videoDuration)
                        continue;

                    string category = item.TryGetProperty("categoria", out var categoryValue)
                        ? categoryValue.GetString() ?? "destacado"
                        : "destacado";
                    string reason = item.TryGetProperty("motivo", out var reasonValue)
                        ? reasonValue.GetString() ?? "Momento destacado"
                        : "Momento destacado";
                    int score = item.TryGetProperty("potencial", out var scoreValue) &&
                                scoreValue.TryGetInt32(out int parsedScore)
                        ? Math.Clamp(parsedScore, 1, 100)
                        : 70;

                    candidatesList.Add(new ClipMoment(
                        start, start + clipDuration, category, reason, score));
                }
            }
            catch (JsonException ex)
            {
                providerErrors += $" Bloque {batchIndex + 1}: {ex.Message}";
            }
        }

        
if (candidatesList.Count == 0)
{
    Console.WriteLine("MARY: activando selección alternativa por marcas de tiempo.");

    bool TryReadFallbackLine(
        string line,
        out double lineStart,
        out double lineEnd,
        out string spokenText)
    {
        lineStart = 0;
        lineEnd = 0;
        spokenText = "";

        int open = line.IndexOf('[');
        int dash = line.IndexOf('-', open + 1);
        int close = line.IndexOf(']', dash + 1);

        if (open < 0 || dash < 0 || close < 0)
            return false;

        if (!double.TryParse(
            line.Substring(open + 1, dash - open - 1),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out lineStart))
            return false;

        if (!double.TryParse(
            line.Substring(dash + 1, close - dash - 1),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out lineEnd))
            return false;

        spokenText = line.Substring(close + 1).Trim();

        return double.IsFinite(lineStart) &&
               double.IsFinite(lineEnd) &&
               lineEnd >= lineStart &&
               spokenText.Length > 0;
    }

    double maxFallbackStart = Math.Max(0, videoDuration - clipDuration);

    var fallbackCandidates = new List<ClipMoment>();

    foreach (string candidateLine in transcriptLines)
    {
        if (!TryReadFallbackLine(
            candidateLine,
            out double lineStart,
            out double lineEnd,
            out _))
            continue;

        double start = Math.Clamp(lineStart, 0, maxFallbackStart);
        int wordCount = 0;

        foreach (string spokenLine in transcriptLines)
        {
            if (!TryReadFallbackLine(
                spokenLine,
                out double segmentStart,
                out double segmentEnd,
                out string spokenText))
                continue;

            if (segmentStart < start + clipDuration &&
                segmentEnd > start)
            {
                wordCount += spokenText.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries).Length;
            }
        }

        if (wordCount == 0)
            continue;

        if (fallbackCandidates.Any(
            m => Math.Abs(m.Start - start) < 1.0))
            continue;

        fallbackCandidates.Add(new ClipMoment(
            start,
            start + clipDuration,
            "destacado",
            "Momento seleccionado automáticamente mediante la transcripción",
            Math.Clamp(45 + wordCount, 45, 95)));
    }

    candidatesList.AddRange(
        fallbackCandidates
            .OrderByDescending(m => m.Potential)
            .Take(Math.Max(desiredCount, 1)));
}

if (candidatesList.Count == 0)
    return ([], "No se encontraron palabras con marcas de tiempo suficientes para seleccionar un clip." + providerErrors);

        var accepted = new List<ClipMoment>();
        foreach (var candidate in candidatesList.OrderByDescending(m => m.Potential))
        {
            if (accepted.Any(existing => Math.Abs(existing.Start - candidate.Start) < clipDuration * 0.85))
                continue;
            accepted.Add(candidate);
            if (accepted.Count >= desiredCount) break;
        }

        return (accepted.OrderBy(m => m.Start).ToList(), null);
    }
    catch (TaskCanceledException)
    {
        return ([], "El análisis automático tardó demasiado. Prueba con un video más corto o menos clips.");
    }
    catch (Exception ex)
    {
        Console.WriteLine("Error en análisis automático de clips: " + ex.Message);
        return ([], "No se pudo analizar automáticamente el video: " + ex.Message);
    }
    finally
    {
        try { if (Directory.Exists(audioDirectory)) Directory.Delete(audioDirectory, true); } catch { }
    }
}

app.MapPost("/generar", async (Solicitud solicitud) =>
{
    try
    {
        if (string.IsNullOrWhiteSpace(solicitud.Tema))
            return Results.BadRequest(new { error = "Escribe un tema." });

        string instrucciones = solicitud.Tipo switch
        {
            "Prompt para imagen" =>
                "ActÃºa como director de arte y creador de prompts. Redacta un prompt visual detallado y listo para usar en un generador de imÃ¡genes. Describe sujeto, escenario, composiciÃ³n, iluminaciÃ³n, paleta de colores, estilo, perspectiva, calidad y formato. Respeta exactamente cualquier texto que el usuario quiera incluir. Responde en espaÃ±ol.",
            "Buscador IA" =>
                "ActÃºa como el asistente de MARY. Responde en espaÃ±ol con claridad, orden y utilidad. Si la pregunta pide datos actuales o noticias, aclara que esta versiÃ³n no consulta Internet en tiempo real. No inventes bÃºsquedas web, fuentes, enlaces ni hechos. Distingue hechos de recomendaciones y reconoce incertidumbre.",
            "Crear prompts" =>
                "ActÃºa como especialista en ingenierÃ­a de prompts. Crea o mejora un prompt claro, especÃ­fico y reutilizable para la herramienta de IA que indique el usuario. Incluye objetivo, contexto, instrucciones, estilo, formato y restricciones necesarias. Si falta el nombre de la herramienta, crea un prompt adaptable. Responde en espaÃ±ol.",
            "Guion de video con audio" =>
                "ActÃºa como productor audiovisual. Crea un plan de video en espaÃ±ol con tÃ­tulo, gancho inicial, escenas con duraciÃ³n, descripciÃ³n visual de cada escena, narraciÃ³n exacta para voz en off, texto en pantalla, sugerencias de mÃºsica y efectos de sonido, y cierre. Adapta la estructura a la duraciÃ³n y formato que indique el usuario. No afirmes que has renderizado ni creado un archivo MP4 o audio; entrega el guion y las instrucciones de producciÃ³n.",
            "ReflexiÃ³n motivacional" =>
                "Escribe una reflexiÃ³n original en espaÃ±ol sobre el tema indicado. Hazla emotiva, natural y fÃ¡cil de narrar. Incluye un comienzo que atrape, una idea central y un cierre memorable. Respeta la duraciÃ³n solicitada.",
            "Podcast" =>
                "Crea un guion de podcast en espaÃ±ol con tÃ­tulo, gancho inicial, presentaciÃ³n, desarrollo con ideas claras, transiciones y cierre. Usa un tono conversacional y respeta la duraciÃ³n solicitada.",
            "Historia o frutinovela" =>
                "Crea una historia original en espaÃ±ol con personajes definidos, conflicto, diÃ¡logos naturales, tensiÃ³n, escenas visuales y un final sorprendente o emotivo. Divide en escenas si ayuda al formato solicitado.",
            "Guion para TikTok y Facebook" =>
                "Crea un guion para TikTok y Facebook en espaÃ±ol. Incluye un gancho fuerte para los primeros segundos, escenas breves, narraciÃ³n, texto en pantalla y un cierre que invite de forma natural a comentar o seguir la pÃ¡gina. Adapta la duraciÃ³n indicada.",
            _ => "Tipo de solicitud no disponible. Elige una herramienta del Buscador IA."
        };

        string prompt = instrucciones + "\n\nTema del usuario: " + solicitud.Tema +
                        "\n\nResponde solamente con el contenido solicitado en espaÃ±ol.";

        string? groqKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
        string? openRouterKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");

        using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(75) };

        async Task<(string? texto, string error)> ConsultarProveedor(
            string url, string clave, string modelo)
        {
            try
            {
                var cuerpo = new
                {
                    model = modelo,
                    messages = new[]
                    {
                        new { role = "system", content = "Eres MARY, una asistente Ãºtil que responde en espaÃ±ol." },
                        new { role = "user", content = prompt }
                    },
                    temperature = 0.7
                };

                using var peticion = new HttpRequestMessage(HttpMethod.Post, url);
                peticion.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", clave);
                peticion.Content = new StringContent(
                    JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

                using var respuesta = await cliente.SendAsync(peticion);
                string contenido = await respuesta.Content.ReadAsStringAsync();

                if (!respuesta.IsSuccessStatusCode)
                    return (null, $"HTTP {(int)respuesta.StatusCode}: {contenido}");

                using var documento = JsonDocument.Parse(contenido);

                if (!documento.RootElement.TryGetProperty("choices", out var choices) ||
                    choices.GetArrayLength() == 0 ||
                    !choices[0].TryGetProperty("message", out var message) ||
                    !message.TryGetProperty("content", out var content))
                    return (null, "El proveedor no devolviÃ³ contenido vÃ¡lido.");

                string? texto = content.GetString();

                return !string.IsNullOrWhiteSpace(texto)
                    ? (texto, "")
                    : (null, "El proveedor devolviÃ³ una respuesta vacÃ­a.");
            }
            catch (Exception ex)
            {
                return (null, ex.Message);
            }
        }

        if (!string.IsNullOrWhiteSpace(groqKey))
        {
            Console.WriteLine("MARY: intentando generar con Groq...");
            var groq = await ConsultarProveedor(
                "https://api.groq.com/openai/v1/chat/completions",
                groqKey,
                "openai/gpt-oss-20b");

            if (groq.texto != null)
            {
                Console.WriteLine("MARY: contenido generado con Groq.");
                return Results.Ok(new { texto = groq.texto, proveedor = "Groq" });
            }

            Console.WriteLine("Groq no disponible; intentando respaldo gratuito.");
        }

        if (!string.IsNullOrWhiteSpace(openRouterKey))
        {
            Console.WriteLine("MARY: intentando generar con OpenRouter gratuito...");
            var respaldo = await ConsultarProveedor(
                "https://openrouter.ai/api/v1/chat/completions",
                openRouterKey,
                "openrouter/free");

            if (respaldo.texto != null)
            {
                Console.WriteLine("MARY: contenido generado con OpenRouter.");
                return Results.Ok(new { texto = respaldo.texto, proveedor = "OpenRouter gratuito" });
            }
        }

        return Results.Problem(
            detail: "MARY no pudo generar el contenido. Revisa las claves y los lÃ­mites gratuitos de Groq y OpenRouter.",
            statusCode: 502);
    }
    catch (TaskCanceledException)
    {
        return Results.Problem(detail: "La solicitud tardÃ³ demasiado. IntÃ©ntalo de nuevo.", statusCode: 504);
    }
    catch (Exception ex)
    {
        Console.WriteLine("ERROR AL GENERAR: " + ex.Message);
        return Results.Problem(detail: "No se pudo generar el contenido. " + ex.Message, statusCode: 500);
    }
});

static async Task<string?> ValidateRemoteMediaUrlAsync(string rawUrl, string mode)
{
    if (string.IsNullOrWhiteSpace(rawUrl) || rawUrl.Length > 2048 || !Uri.TryCreate(rawUrl, UriKind.Absolute, out var uri))
        return "Escribe una URL completa y válida.";

    string scheme = uri.Scheme.ToLowerInvariant();
    if (uri.UserInfo.Length > 0)
        return "No pegues enlaces que contengan usuario o contraseña.";
    if (scheme is not ("http" or "https" or "rtmp" or "rtmps"))
        return "Protocolo no admitido. Usa HTTP/HTTPS para archivos y HLS, o RTMP/RTMPS para una señal en vivo.";

    bool portAllowed = scheme switch
    {
        "http" => uri.Port == 80,
        "https" => uri.Port == 443,
        "rtmp" => uri.Port == 1935,
        "rtmps" => uri.Port == 443,
        _ => false
    };
    if (!portAllowed)
        return "El puerto de ese enlace no está permitido por seguridad. Usa HTTP 80, HTTPS 443, RTMP 1935 o RTMPS 443.";

    if (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
        return "No se permiten direcciones locales o privadas.";

    try
    {
        IPAddress[] addresses;
        if (IPAddress.TryParse(uri.DnsSafeHost, out var literalAddress))
            addresses = [literalAddress];
        else
            addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost);

        if (addresses.Length == 0 || addresses.Any(address => !IsPublicInternetAddress(address)))
            return "El servidor del enlace no parece tener una dirección pública. Por seguridad, MARY no puede conectarse a redes privadas.";
    }
    catch
    {
        return "MARY no pudo resolver el servidor de ese enlace. Comprueba la dirección e inténtalo de nuevo.";
    }

    string path = uri.AbsolutePath.ToLowerInvariant();
    string extension = Path.GetExtension(path);
    if (mode == "directo")
    {
        if (scheme is not ("http" or "https"))
            return "Para un archivo directo usa un enlace HTTP o HTTPS.";
        if (extension is not (".mp4" or ".mov" or ".m4v" or ".webm" or ".mkv" or ".avi" or ".m3u8"))
            return "Ese enlace no parece un archivo de video directo. Se admiten MP4, MOV, WEBM, MKV, AVI o una lista HLS .m3u8.";
    }
    else if (mode == "live")
    {
        bool hlsLive = (scheme is "http" or "https") && extension == ".m3u8";
        bool rtmpLive = (scheme is "rtmp" or "rtmps");
        if (!hlsLive && !rtmpLive)
            return "Para LIVE usa una URL HLS terminada en .m3u8 o una señal RTMP/RTMPS.";
    }

    return null;
}

static bool IsPublicInternetAddress(IPAddress address)
{
    if (address.IsIPv4MappedToIPv6)
        address = address.MapToIPv4();
    if (IPAddress.IsLoopback(address) || address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast)
        return false;

    byte[] b = address.GetAddressBytes();
    if (address.AddressFamily == AddressFamily.InterNetwork)
    {
        if (b[0] == 0 || b[0] == 10 || b[0] == 127 || b[0] >= 224)
            return false;
        if (b[0] == 100 && b[1] >= 64 && b[1] <= 127) return false;
        if (b[0] == 169 && b[1] == 254) return false;
        if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return false;
        if (b[0] == 192 && b[1] == 168) return false;
        if (b[0] == 192 && b[1] == 0 && b[2] == 0) return false;
        if (b[0] == 192 && b[1] == 0 && b[2] == 2) return false;
        if (b[0] == 198 && (b[1] == 18 || b[1] == 19)) return false;
        if (b[0] == 198 && b[1] == 51 && b[2] == 100) return false;
        if (b[0] == 203 && b[1] == 0 && b[2] == 113) return false;
        return true;
    }

    if (address.AddressFamily == AddressFamily.InterNetworkV6)
    {
        // Solo permite unicast global 2000::/3 y bloquea el prefijo de documentación.
        if ((b[0] & 0xE0) != 0x20) return false;
        if (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x0D && b[3] == 0xB8) return false;
        return true;
    }

    return false;
}


app.MapPost("/live/iniciar", async (HttpRequest request, IWebHostEnvironment environment) =>
{
    var solicitud = await request.ReadFromJsonAsync<LiveCaptureRequest>();

    if (solicitud == null || string.IsNullOrWhiteSpace(solicitud.Url))
        return Results.BadRequest(new { error = "Escribe el enlace de la transmisión LIVE." });

    if (!solicitud.Autorizado)
        return Results.BadRequest(new { error = "Confirma que tienes permiso para grabar esta transmisión." });

    int segundos = solicitud.Minutos switch
    {
        1 => 60,
        5 => 300,
        10 => 600,
        _ => 0
    };

    if (segundos == 0)
        return Results.BadRequest(new { error = "Elige 1, 5 o 10 minutos." });

    string url = solicitud.Url.Trim();
    bool plataforma = IsSupportedPlatformVideoUrl(url);

    if (!plataforma)
    {
        string? validacion = await ValidateRemoteMediaUrlAsync(url, "live");
        if (validacion != null)
            return Results.BadRequest(new { error = validacion });
    }

    string id = Guid.NewGuid().ToString("N");
    string carpeta = Path.Combine(environment.ContentRootPath, "App_Data", "live", id);
    Directory.CreateDirectory(carpeta);

    string archivo = Path.Combine(carpeta, "captura.mp4");

    var job = new LiveCaptureJob
    {
        Status = "iniciando",
        DurationSeconds = segundos,
        FilePath = archivo
    };

    liveCaptures[id] = job;

    _ = Task.Run(async () =>
    {
        try
        {
            string[] streamUrls = { url };

            if (plataforma)
            {
                var yt = new ProcessStartInfo
                {
                    FileName = "yt-dlp",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                string? cookiesTempPath = null;

                if (OperatingSystem.IsLinux())
                {
                    const string cookiesPath = "/etc/secrets/youtube-cookies.txt";
                    if (File.Exists(cookiesPath))
                    {
                        cookiesTempPath = Path.Combine(
                            Path.GetTempPath(),
                            $"mary-cookies-{Guid.NewGuid():N}.txt"
                        );

                        File.Copy(cookiesPath, cookiesTempPath, true);
                        yt.ArgumentList.Add("--cookies");
                        yt.ArgumentList.Add(cookiesTempPath);
                    }
                }

                yt.ArgumentList.Add("--verbose");
                yt.ArgumentList.Add("--no-warnings");
                yt.ArgumentList.Add("--no-playlist");
                yt.ArgumentList.Add("--no-live-from-start");
                yt.ArgumentList.Add("--format");
                yt.ArgumentList.Add("bestvideo[height<=3840]+bestaudio/best[height<=3840]");
                yt.ArgumentList.Add("--get-url");
                yt.ArgumentList.Add(url);

                using var extractor = Process.Start(yt)
                    ?? throw new Exception("No se pudo iniciar yt-dlp.");

                Task<string> salida = extractor.StandardOutput.ReadToEndAsync();
                Task<string> errores = extractor.StandardError.ReadToEndAsync();

                using var limite = new CancellationTokenSource(TimeSpan.FromMinutes(5));
                try
                {
                    await extractor.WaitForExitAsync(limite.Token);
                }
                finally
                {
                    if (cookiesTempPath is not null)
                    {
                        try { File.Delete(cookiesTempPath); } catch { }
                        cookiesTempPath = null;
                    }
                }

                string resultado = (await salida).Trim();
                string errorYt = await errores;

                if (extractor.ExitCode != 0 || string.IsNullOrWhiteSpace(resultado))
                    throw new Exception("No se pudo acceder a la transmisión: " + errorYt);

                string[] urls = resultado.Split(
                    new[] { '\r', '\n' },
                    StringSplitOptions.RemoveEmptyEntries
                );

                if (urls.Length < 1 || urls.Length > 2)
                    throw new Exception("La plataforma entregó una cantidad de señales no compatible.");

                streamUrls = urls;
            }

            job.Status = "grabando";

            var ff = new ProcessStartInfo
            {
                FileName = "ffmpeg",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            var argumentos = new List<string>
            {
                "-hide_banner",
                "-loglevel", "error",
                "-y"
            };

            foreach (string entrada in streamUrls)
            {
                argumentos.Add("-i");
                argumentos.Add(entrada);
            }

            argumentos.AddRange(new[]
            {
                "-t", segundos.ToString(),
                "-map", "0:v:0"
            });

            if (streamUrls.Length == 2)
            {
                argumentos.AddRange(new[] { "-map", "1:a:0" });
            }
            else
            {
                argumentos.AddRange(new[] { "-map", "0:a?" });
            }

            argumentos.AddRange(new[]
            {
                "-c:v", "libx264", "-preset", "veryfast", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "128k", "-ac", "2",
                "-fs", "1099511627776",
                "-movflags", "+faststart",
                archivo
            });

            foreach (string argumento in argumentos)
                ff.ArgumentList.Add(argumento);

            using var grabador = Process.Start(ff)
                ?? throw new Exception("No se pudo iniciar FFmpeg.");

            Task<string> erroresFf = grabador.StandardError.ReadToEndAsync();

            using var tiempo = new CancellationTokenSource(
                TimeSpan.FromSeconds(segundos + 300)
            );

            await grabador.WaitForExitAsync(tiempo.Token);

            string errorFfmpeg = await erroresFf;

            if (grabador.ExitCode != 0 || !File.Exists(archivo) ||
                new FileInfo(archivo).Length == 0)
            {
                throw new Exception("La captura no pudo completarse: " + errorFfmpeg);
            }

            job.Status = "listo";
        }
        catch (Exception ex)
        {
            job.Status = "error";
            job.Error = ex.Message;
        }
    });

    return Results.Ok(new
    {
        id,
        estado = "iniciando",
        mensaje = "MARY está preparando la captura LIVE."
    });
});

app.MapGet("/live/estado/{id}", (string id) =>
{
    if (!liveCaptures.TryGetValue(id, out var job))
        return Results.NotFound(new { error = "No se encontró esta captura." });

    return Results.Ok(new
    {
        id,
        estado = job.Status,
        error = job.Error,
        duracionSegundos = job.DurationSeconds,
        disponible = job.Status == "listo"
    });
});

app.MapGet("/live/descargar/{id}", (string id) =>
{
    if (!liveCaptures.TryGetValue(id, out var job))
        return Results.NotFound(new { error = "No se encontró esta captura." });

    if (job.Status != "listo" || !File.Exists(job.FilePath))
        return Results.BadRequest(new { error = "La grabación todavía no está disponible." });

    return Results.File(
        job.FilePath,
        "video/mp4",
        "mary-live-" + id + ".mp4"
    );
});

app.Run();

public record ClipMoment(double Start, double End, string Category, string Reason, int Potential);
public record Solicitud(string Tipo, string Tema);
public record LiveCaptureRequest(string Url, int Minutos, bool Autorizado);
public class LiveCaptureJob { public string Status { get; set; } = System.String.Empty; public string Error { get; set; } = System.String.Empty; public string FilePath { get; set; } = System.String.Empty; public int DurationSeconds { get; set; } }
