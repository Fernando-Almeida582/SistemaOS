import Foundation
import SQLite3
import CommonCrypto
import Security

struct Failure: LocalizedError { let message: String; var errorDescription: String? { message }; init(_ s: String) {message=s} }
struct Row: Identifiable, Hashable {
    var values: [String:String]
    var id: Int64 { Int64(self["id"]) ?? 0 }
    subscript(_ key:String) -> String { values[key] ?? "" }
}
final class Database {
    var handle: OpaquePointer?
    let folder: URL
    let path: URL
    init(folder: URL = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0].appendingPathComponent("SistemaOS")) throws {
        self.folder=folder; path=folder.appendingPathComponent("Data/sistema_os.db")
        try FileManager.default.createDirectory(at:path.deletingLastPathComponent(),withIntermediateDirectories:true)
        guard sqlite3_open(path.path,&handle)==SQLITE_OK else {throw Failure("Não foi possível abrir o banco.")}
        sqlite3_busy_timeout(handle,5000)
        try exec("PRAGMA foreign_keys=ON")
        var err: UnsafeMutablePointer<CChar>?
        if sqlite3_exec(handle,schema,nil,nil,&err) != SQLITE_OK {let message=err.map{String(cString:$0)} ?? "Erro no schema";sqlite3_free(err);throw Failure(message)}
        for key in ["company_name","company_document","company_phone","company_email","company_address"] {
            try exec("INSERT OR IGNORE INTO settings(key,value) VALUES(?,?)",[key,key=="company_name" ? "Minha Empresa":""])
        }
    }
    deinit {sqlite3_close(handle)}
    func statement(_ sql:String,_ params:[String?]) throws -> OpaquePointer {
        var s:OpaquePointer?
        guard sqlite3_prepare_v2(handle,sql,-1,&s,nil)==SQLITE_OK, let s else {throw Failure(String(cString:sqlite3_errmsg(handle)))}
        for (i,p) in params.enumerated() {
            if let p { sqlite3_bind_text(s,Int32(i+1),p,-1,unsafeBitCast(-1,to:sqlite3_destructor_type.self)) }
            else {sqlite3_bind_null(s,Int32(i+1))}
        }
        return s
    }
    @discardableResult func exec(_ sql:String,_ params:[String?]=[]) throws -> Int64 {
        let s=try statement(sql,params);defer{sqlite3_finalize(s)}
        guard sqlite3_step(s)==SQLITE_DONE else {throw Failure(String(cString:sqlite3_errmsg(handle)))}
        return sqlite3_last_insert_rowid(handle)
    }
    func rows(_ sql:String,_ params:[String?]=[]) throws -> [Row] {
        let s=try statement(sql,params);defer{sqlite3_finalize(s)};var result=[Row]()
        while true {
            let status=sqlite3_step(s); if status==SQLITE_DONE {break}
            guard status==SQLITE_ROW else {throw Failure(String(cString:sqlite3_errmsg(handle)))}
            var v=[String:String]()
            for i in 0..<sqlite3_column_count(s) {v[String(cString:sqlite3_column_name(s,i))]=sqlite3_column_text(s,i).map{String(cString:$0)} ?? ""}
            result.append(Row(values:v))
        };return result
    }
    func transaction<T>(_ body:() throws -> T) throws -> T {
        try exec("BEGIN IMMEDIATE");do{let r=try body();try exec("COMMIT");return r}catch{try? exec("ROLLBACK");throw error}
    }
    func backup() throws -> URL {
        let dir=folder.appendingPathComponent("Backups");try FileManager.default.createDirectory(at:dir,withIntermediateDirectories:true)
        let url=dir.appendingPathComponent("sistema_os_\(Int(Date().timeIntervalSince1970))-\(UUID().uuidString.prefix(6)).db")
        var target:OpaquePointer?;guard sqlite3_open(url.path,&target)==SQLITE_OK else {throw Failure("Não foi possível criar o backup.")};defer{sqlite3_close(target)}
        guard let backup=sqlite3_backup_init(target,"main",handle,"main") else {throw Failure("Falha ao iniciar backup.")}
        let status=sqlite3_backup_step(backup,-1);let finished=sqlite3_backup_finish(backup)
        guard status==SQLITE_DONE && finished==SQLITE_OK else {throw Failure("Falha ao copiar banco.")}
        let files=try FileManager.default.contentsOfDirectory(at:dir,includingPropertiesForKeys:[.creationDateKey])
        for file in files where file.lastPathComponent.hasPrefix("sistema_os_") && file.pathExtension=="db" {
            if let created=try file.resourceValues(forKeys:[.creationDateKey]).creationDate, created < Date().addingTimeInterval(-30*86400) {try FileManager.default.removeItem(at:file)}
        };return url
    }
    func setting(_ key:String) -> String {(try? rows("SELECT value FROM settings WHERE key=?",[key]).first?["value"]) ?? ""}
}
enum Password {
    static func derive(_ password:String,_ salt:Data) -> Data {
        var out=Data(count:32);let bytes=Array(password.utf8)
        out.withUnsafeMutableBytes { dest in salt.withUnsafeBytes { s in bytes.withUnsafeBytes { p in
            _=CCKeyDerivationPBKDF(CCPBKDFAlgorithm(kCCPBKDF2),p.baseAddress?.assumingMemoryBound(to:CChar.self),bytes.count,s.baseAddress?.assumingMemoryBound(to:UInt8.self),salt.count,CCPseudoRandomAlgorithm(kCCPRFHmacAlgSHA256),120000,dest.baseAddress?.assumingMemoryBound(to:UInt8.self),32)
        }}};return out
    }
    static func hash(_ password:String) throws -> String {
        var salt=Data(count:16);let status=salt.withUnsafeMutableBytes{SecRandomCopyBytes(kSecRandomDefault,16,$0.baseAddress!)}
        guard status==errSecSuccess else {throw Failure("Falha ao gerar senha segura.")}
        return salt.base64EncodedString()+":"+derive(password,salt).base64EncodedString()
    }
    static func verify(_ password:String,_ stored:String) -> Bool {
        let parts=stored.split(separator:":");guard parts.count==2,let salt=Data(base64Encoded:String(parts[0])),let expected=Data(base64Encoded:String(parts[1])),expected.count==32 else {return false}
        let actual=derive(password,salt);var diff:UInt8=0;for i in 0..<32 {diff |= actual[i] ^ expected[i]};return diff==0
    }
    static func validate(_ password:String) throws {if password.utf16.count<12 {throw Failure("A senha deve ter pelo menos 12 caracteres.")}}
}
func now() -> String { ISO8601DateFormatter().string(from:Date()) }
func money(_ text:String) -> Decimal? {
    let f=NumberFormatter();f.locale=Locale(identifier:"pt_BR");f.numberStyle = .decimal;f.generatesDecimalNumbers=true
    return (f.number(from:text) as? NSDecimalNumber)?.decimalValue
}
