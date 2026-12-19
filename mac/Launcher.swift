import AppKit
import WebKit
import UniformTypeIdentifiers
import ServiceManagement
import NetFS

final class Launcher: NSObject, NSApplicationDelegate, WKUIDelegate, WKNavigationDelegate, WKDownloadDelegate, NSWindowDelegate, WKScriptMessageHandler, NSDraggingSource, NSFilePromiseProviderDelegate {
    private var tray:NSStatusItem?
    let server = Process(), input = Pipe(), output = Pipe()
    var window: NSWindow!
    var web: WKWebView!
    var origin: URL?
    var quitting = false
    let test = ProcessInfo.processInfo.environment["XUNDROP_UI_TEST"] == "1"
    var ownedDisk:URL?
    var mountedHost=""
    var mounting=false
    var joiningAtLogin=false
    func unmount5()->Bool{
        guard let url=ownedDisk else{return true}
        do{
            if FileManager.default.mountedVolumeURLs(includingResourceValuesForKeys:nil)?.contains(url)==true{try NSWorkspace.shared.unmountAndEjectDevice(at:url)}
            ownedDisk=nil;return true
        }catch{return false}
    }
    lazy var chatTone:NSSound? = NSSound(named:NSSound.Name("Glass")) ?? NSSound(named:NSSound.Name("Ping"))
    func playMessage(){
        guard let tone=chatTone else{NSSound.beep();return}
        if tone.isPlaying{tone.stop()}
        if !tone.play(){NSSound.beep()}
    }
    var armed:[[String:Any]]=[]
    var completions:[String:(Error?)->Void]=[:]
    func jsDrop(_ data:[String:String]){
        guard let d=try? JSONSerialization.data(withJSONObject:data),let json=String(data:d,encoding:.utf8) else{return}
        web.evaluateJavaScript("window.dispatchEvent(new CustomEvent('drop4',{detail:"+json+"}))")
    }
    func userContentController(_ c:WKUserContentController,didReceive m:WKScriptMessage){
        guard m.frameInfo.isMainFrame,let u=m.frameInfo.request.url,u.host=="127.0.0.1",u.port==origin?.port,u.scheme=="http",let msg=m.body as? [String:Any],let kind=msg["type"] as? String else{return}
        switch kind{
        case "arm":armed=msg["value"] as? [[String:Any]] ?? []
        case "clear":armed=[]
        case "notify":playMessage();showWindow()
        case "tone":playMessage()
        case "done","error":
            if let id=msg["value"] as? String {completions.removeValue(forKey:id)?(kind=="done" ? nil : CocoaError(.fileWriteUnknown))}
        default:break
        }
    }
    func watchDrag(){
        NSEvent.addLocalMonitorForEvents(matching:[.leftMouseDragged,.leftMouseUp,.leftMouseDown]){[weak self] e in
            guard let s=self else{return e}
            if e.type != .leftMouseDragged{s.armed=[];return e}
            guard e.window==s.window,!s.armed.isEmpty,!s.window.frame.contains(NSEvent.mouseLocation) else{return e}
            let data=s.armed;s.armed=[]
            let items=data.compactMap{row -> NSDraggingItem? in
                guard let name=row["name"] as? String,!name.isEmpty,!name.contains("/"),!name.contains(":"),name != ".",name != ".." else{return nil}
                let type:UTType=(row["folder"] as? Bool == true) ? .folder : (UTType(filenameExtension:(name as NSString).pathExtension) ?? .data)
                let p=NSFilePromiseProvider(fileType:type.identifier,delegate:s);p.userInfo=row
                let it=NSDraggingItem(pasteboardWriter:p)
                let pt=s.web.convert(e.locationInWindow,from:nil)
                it.setDraggingFrame(NSRect(x:pt.x-20,y:pt.y-20,width:40,height:40),contents:NSWorkspace.shared.icon(for:type))
                return it
            }
            if items.count != data.count{s.jsDrop(["type":"end"]);return e}
            s.web.beginDraggingSession(with:items,event:e,source:s)
            return nil
        }
    }
    func draggingSession(_ session:NSDraggingSession,sourceOperationMaskFor context:NSDraggingContext)->NSDragOperation{context == .outsideApplication ? .copy : []}
    func draggingSession(_ session:NSDraggingSession,endedAt point:NSPoint,operation:NSDragOperation){jsDrop(["type":"end"])}
    func filePromiseProvider(_ p:NSFilePromiseProvider,fileNameForType type:String)->String{
        (p.userInfo as? [String:Any])?["name"] as? String ?? "XunDrop"
    }
    func operationQueue(for filePromiseProvider:NSFilePromiseProvider)->OperationQueue{.main}
    func filePromiseProvider(_ p:NSFilePromiseProvider,writePromiseTo url:URL,completionHandler done:@escaping(Error?)->Void){
        guard let id=(p.userInfo as? [String:Any])?["id"] as? String,url.isFileURL else{done(CocoaError(.fileWriteUnknown));return}
        completions[id]=done
        jsDrop(["type":"write","id":id,"path":url.deletingLastPathComponent().path])
    }
    func applicationDidFinishLaunching(_ notification: Notification) {
        let bar = NSMenu()
        NSApp.mainMenu = bar
        func menu(_ name:String,_ entries:[(String,String,String)]) {
            let sub = NSMenu(title:name)
            bar.addItem(withTitle:name,action:nil,keyEquivalent:"").submenu = sub
            for (title,action,key) in entries {
                sub.addItem(withTitle:title,action:NSSelectorFromString(action),keyEquivalent:key)
            }
        }
        menu("XunDrop",[("关于熙俊快传","orderFrontStandardAboutPanel:",""),("隐藏熙俊快传","hide:","h"),("退出熙俊快传","terminate:","q")])
        menu("文件",[("主机控制台","consoleView:",","),("刷新窗口","refresh:","r"),("关闭窗口","performClose:","w")])
        menu("编辑",[("撤销","undo:","z"),("重做","redo:","Z"),("剪切","cut:","x"),("复制","copy:","c"),("粘贴","paste:","v"),("全选","selectAll:","a")])
        menu("窗口",[("最小化","performMiniaturize:","m"),("缩放","performZoom:","")])
        let cfg = WKWebViewConfiguration()
        if test {cfg.websiteDataStore = .nonPersistent()}
        cfg.userContentController.add(self,name:"drop4");watchDrag()
        cfg.applicationNameForUserAgent = "XunDropDesktop30"
        cfg.preferences.javaScriptCanOpenWindowsAutomatically = true
        if test {
            let capture = "window.problems=[];window.addEventListener('error',e=>problems.push([e.message,e.lineno,e.error?.stack]));window.addEventListener('unhandledrejection',e=>problems.push(String(e.reason)));"
            cfg.userContentController.addUserScript(WKUserScript(source:capture,injectionTime:.atDocumentStart,forMainFrameOnly:true))
        }
        web = WKWebView(frame:.zero, configuration:cfg)
        web.uiDelegate = self
        web.navigationDelegate = self
        web.allowsBackForwardNavigationGestures = true
        let screen = NSScreen.main?.visibleFrame ?? NSRect(x:0,y:0,width:1280,height:800)
        window = NSWindow(contentRect:NSRect(x:0,y:0,width:min(1380,screen.width*0.92),height:min(880,screen.height*0.88)),styleMask:[.titled,.closable,.resizable,.miniaturizable],backing:.buffered,defer:false)
        window.title = "熙俊快传 · XunDrop 3.0.2 Pro"
        window.minSize = NSSize(width:820,height:540)
        window.isReleasedWhenClosed = false
        window.delegate = self
        window.contentView = web
        window.center()
        joiningAtLogin = NSAppleEventManager.shared().currentAppleEvent?.paramDescriptor(forKeyword:keyAEPropData)?.enumCodeValue == keyAELaunchedAsLogInItem
        if !test && !joiningAtLogin { window.setFrameAutosaveName("XunDrop"); window.makeKeyAndOrderFront(nil); NSApp.activate(ignoringOtherApps:true) }
        let root = Bundle.main.resourceURL!.appendingPathComponent("Service")
        server.executableURL = root.appendingPathComponent("dotnet")
        server.arguments = [root.appendingPathComponent("XunDropService.dll").path]
        server.currentDirectoryURL = root
        var env=ProcessInfo.processInfo.environment
        env["XD_LOGIN_ACTIVE"]=SMAppService.mainApp.status == .enabled ? "1":"0"
        server.environment=env
        server.standardInput = input
        server.standardOutput = output
        server.terminationHandler = { _ in DispatchQueue.main.asyncAfter(deadline:.now()+0.4) {
            if !self.quitting {self.fail("快传服务已停止，请重新打开应用。")}
        }}
        do { try server.run() } catch {fail(error.localizedDescription);return}
        DispatchQueue.global().async {
            let fh = self.output.fileHandleForReading
            var data = Data()
            while true {
                let part = fh.availableData
                if part.isEmpty {break}
                data.append(part)
                while let i = data.firstIndex(of:10) {
                    let line = data[..<i]
                    data.removeSubrange(...i)
                    if let msg = try? JSONSerialization.jsonObject(with:line) as? [String:Any] {
                        DispatchQueue.main.async {self.receive(msg)}
                    }
                }
            }
        }
        if test {DispatchQueue.main.asyncAfter(deadline:.now()+16){self.fail("启动超时")}}
    }
    @objc func consoleView(_ sender:Any?) {web.evaluateJavaScript("document.querySelector('.onboarding30[open]')?.close();document.querySelector('.host30')?.click()")}
    @objc func refresh(_ sender:Any?) {if let url = origin {web.load(URLRequest(url:url))}}
    func fail(_ why:String) {
        if test {print("ERROR",why)} else {let a=NSAlert();a.messageText=why;a.runModal()}
        NSApp.terminate(nil)
    }
    func receive(_ msg:[String:Any]) {
        let op = msg["op"] as? String ?? ""
        let path = msg["path"] as? String ?? ""
        let file = URL(fileURLWithPath:path)
        func reply(_ result:String) {
            if let id = msg["id"] as? String,let data = try? JSONSerialization.data(withJSONObject:["id":id,"path":result]){
                try? input.fileHandleForWriting.write(contentsOf:data+Data([10]))
            }
        }
        switch op {
        case "login":
            do{
                if path=="on"{try SMAppService.mainApp.register()}else{try SMAppService.mainApp.unregister()}
                reply(SMAppService.mainApp.status == .requiresApproval ? "请在系统设置的登录项中允许熙俊快传":"ok")
            }catch{reply(error.localizedDescription)}
        case "mount":
            guard !mounting,let u=URL(string:path),let host=u.host,["http","https"].contains(u.scheme),u.user==nil else{reply("挂载地址无效或正在挂载");return}
            guard unmount5() else{reply("请先关闭正在使用的挂载文件");return}
            mounting=true
            let old=Set(FileManager.default.mountedVolumeURLs(includingResourceValuesForKeys:nil) ?? [])
            DispatchQueue.global().async{
                var result:Unmanaged<CFArray>?
                let rc=NetFSMountURLSync(u as CFURL,nil,nil,nil,nil,nil,&result)
                let paths=result?.takeRetainedValue() as? [String] ?? []
                DispatchQueue.main.async{
                    self.mounting=false
                    guard rc==0,let path=paths.first,path.hasPrefix("/Volumes/") else{reply("访达挂载失败（\(rc)），请检查证书、密码和网络");return}
                    let url=URL(fileURLWithPath:path,isDirectory:true)
                    guard !old.contains(url) else{reply("该磁盘已由其他程序挂载，请在访达中管理");return}
                    self.ownedDisk=url;self.mountedHost=host
                    reply(path);NSWorkspace.shared.open(url)
                }
            }
        case "unmount":reply(unmount5() ? "ok":"磁盘正在使用，请关闭文件后再试")
        case "openSaved":
            if ["txt","pdf","jpg","jpeg","png","gif","webp","mp4","wav","mp3","mov"].contains(file.pathExtension.lowercased()){NSWorkspace.shared.open(file)}
            else{let a=NSAlert();a.messageText="确认来源可信后再打开此文件";a.informativeText=path;a.addButton(withTitle:"取消");a.addButton(withTitle:"打开");if a.runModal() == .alertSecondButtonReturn{NSWorkspace.shared.open(file)}}
        case "ready":
            if joiningAtLogin{_ = windowShouldClose(window)}
            window.level = (msg["topmost"] as? Bool)==true ? .floating:.normal
            origin = URL(string:msg["url"] as! String)
            refresh(nil)
        case "error":fail(msg["message"] as? String ?? "无法启动服务")
        case "share","save":
            let p=NSOpenPanel()
            p.canChooseFiles=false;p.canChooseDirectories=true;p.canCreateDirectories=true
            p.prompt = op=="share" ? "选择共享目录":"选择保存位置"
            p.message = op=="share" ? "请选择要共享的文件夹。启动共享后，同一局域网的设备可按所设权限访问其中的文件。":"选择接收文件的文件夹"
            p.beginSheetModal(for:window){r in reply(r == .OK ? p.url?.resolvingSymlinksInPath().path ?? "" : "")}
        case "trash":
            do {try FileManager.default.trashItem(at:file,resultingItemURL:nil);reply("ok")}catch{reply("")}
        case "reveal":
            if (try? file.resourceValues(forKeys:[.isDirectoryKey,.isPackageKey])).map({$0.isDirectory==true && $0.isPackage != true}) == true {NSWorkspace.shared.open(file)}
            else {NSWorkspace.shared.activateFileViewerSelecting([file])}
        case "open":if let u=URL(string:msg["url"] as? String ?? ""){external(u)}
        case "top":window.level = (msg["value"] as? Bool)==true ? .floating:.normal
        case "quit":NSApp.terminate(nil)
        default:break
        }
    }
    func external(_ u:URL){if ["http","https"].contains(u.scheme){NSWorkspace.shared.open(u)}}
    func applicationShouldTerminateAfterLastWindowClosed(_ sender:NSApplication)->Bool {false}
    func windowShouldClose(_ sender:NSWindow)->Bool {
        if quitting {return true}
        if tray==nil {
            let item=NSStatusBar.system.statusItem(withLength:NSStatusItem.squareLength)
            item.button?.image=NSImage(systemSymbolName:"arrow.left.arrow.right.square",accessibilityDescription:"熙俊快传")
            item.button?.toolTip="熙俊快传正在后台运行"
            let menu=NSMenu()
            let show=menu.addItem(withTitle:"显示熙俊快传",action:#selector(showWindow),keyEquivalent:"")
            show.target=self
            menu.addItem(.separator())
            menu.addItem(withTitle:"退出并停止共享",action:#selector(NSApplication.terminate(_:)),keyEquivalent:"q")
            item.menu=menu
            tray=item
        }
        sender.orderOut(nil)
        return false
    }
    @objc func showWindow() {
        if let item=tray {NSStatusBar.system.removeStatusItem(item);tray=nil}
        window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps:true)
    }
    func applicationShouldHandleReopen(_ sender:NSApplication,hasVisibleWindows flag:Bool)->Bool {
        showWindow()
        return true
    }
    func webViewWebContentProcessDidTerminate(_ webView:WKWebView){refresh(nil)}
    func applicationWillTerminate(_ notification:Notification){
        quitting=true;_ = unmount5();try? input.fileHandleForWriting.close()
        if server.isRunning {for _ in 0..<25 {if !server.isRunning {break};Thread.sleep(forTimeInterval:0.04)};if server.isRunning {server.terminate()}}
    }
    func webView(_ webView:WKWebView,didFinish navigation:WKNavigation!) {
        if test {DispatchQueue.main.asyncAfter(deadline:.now()+2){
            self.window.performClose(nil)
            let hidden = !self.window.isVisible && self.tray != nil && self.server.isRunning
            self.showWindow()
            print("hide / reopen:", hidden && self.window.isVisible && self.tray == nil && self.server.isRunning)
            webView.evaluateJavaScript("JSON.stringify([window.problems,document.title,navigator.userAgent,document.body.innerText.slice(0,800),!!document.querySelector('.onboarding30[open]')])"){v,e in print(v ?? String(describing:e));NSApp.terminate(nil)}
        }}
    }
    func webView(_ w:WKWebView,decidePolicyFor a:WKNavigationAction,decisionHandler h:@escaping(WKNavigationActionPolicy)->Void){
        if let u=a.request.url, a.targetFrame?.isMainFrame != false, ["https","http"].contains(u.scheme), u.host != "127.0.0.1" || u.port != origin?.port || u.scheme != "http" {external(u);h(.cancel);return}
        h(a.shouldPerformDownload ? .download:.allow)
    }
    func webView(_ w:WKWebView,decidePolicyFor r:WKNavigationResponse,decisionHandler h:@escaping(WKNavigationResponsePolicy)->Void){
        let attached=(r.response as? HTTPURLResponse)?.value(forHTTPHeaderField:"Content-Disposition")?.lowercased().hasPrefix("attachment") ?? false
        h(!r.canShowMIMEType || attached ? .download:.allow)
    }
    func webView(_ w:WKWebView,navigationAction a:WKNavigationAction,didBecome d:WKDownload){d.delegate=self}
    func webView(_ w:WKWebView,navigationResponse r:WKNavigationResponse,didBecome d:WKDownload){d.delegate=self}
    func download(_ d:WKDownload,decideDestinationUsing r:URLResponse,suggestedFilename n:String,completionHandler h:@escaping(URL?)->Void){
        let p=NSSavePanel();p.nameFieldStringValue=(n as NSString).lastPathComponent
        p.beginSheetModal(for:window){v in h(v == .OK ? p.url:nil)}
    }
    func webView(_ w:WKWebView,createWebViewWith c:WKWebViewConfiguration,for a:WKNavigationAction,windowFeatures f:WKWindowFeatures)->WKWebView?{if let u=a.request.url {external(u)};return nil}
    func webView(_ w:WKWebView,runOpenPanelWith p:WKOpenPanelParameters,initiatedByFrame f:WKFrameInfo,completionHandler h:@escaping([URL]?)->Void){
        let a=NSOpenPanel();a.canChooseDirectories=p.allowsDirectories;a.allowsMultipleSelection=p.allowsMultipleSelection
        a.beginSheetModal(for:window){r in h(r == .OK ? a.urls:nil)}
    }
    func webView(_ w:WKWebView,runJavaScriptAlertPanelWithMessage m:String,initiatedByFrame f:WKFrameInfo,completionHandler h:@escaping()->Void){let a=NSAlert();a.messageText=m;a.runModal();h()}
    func webView(_ w:WKWebView,runJavaScriptConfirmPanelWithMessage m:String,initiatedByFrame f:WKFrameInfo,completionHandler h:@escaping(Bool)->Void){let a=NSAlert();a.messageText=m;a.addButton(withTitle:"确定");a.addButton(withTitle:"取消");h(a.runModal() == .alertFirstButtonReturn)}
    func webView(_ w:WKWebView,runJavaScriptTextInputPanelWithPrompt m:String,defaultText t:String?,initiatedByFrame f:WKFrameInfo,completionHandler h:@escaping(String?)->Void){let a=NSAlert();a.messageText=m;let v=NSTextField(frame:NSRect(x:0,y:0,width:320,height:26));v.stringValue=t ?? "";a.accessoryView=v;a.window.initialFirstResponder=v;a.addButton(withTitle:"确定");a.addButton(withTitle:"取消");h(a.runModal() == .alertFirstButtonReturn ? v.stringValue:nil)}
}
let app = NSApplication.shared
let delegate = Launcher()
app.delegate = delegate
app.setActivationPolicy(delegate.test ? .accessory:.regular)
app.run()
