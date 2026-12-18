using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Almox
{
    // O adaptador do Windows é o único componente que depende de winsqlite3.dll.
    internal sealed class Database : IDisposable
    {
        internal IntPtr Handle { get; private set; }

        internal Database(string path)
        {
            IntPtr handle;
            int result = Native.sqlite3_open16(path, out handle);
            Handle = handle;
            try
            {
                Require(result);
                Require(Native.sqlite3_busy_timeout(Handle, 3000));
                Execute("PRAGMA foreign_keys = ON");
            }
            catch { Dispose(); throw; }
        }

        internal void Require(int result)
        {
            if (result == 0) return;
            string detail = Handle == IntPtr.Zero ? result.ToString() :
                Marshal.PtrToStringUni(Native.sqlite3_errmsg16(Handle));
            throw new IOException("Falha no banco de dados. " + detail);
        }

        internal Statement Prepare(string sql, params object[] values)
        {
            return new Statement(this, sql, values);
        }

        internal void Execute(string sql, params object[] values)
        {
            using (var statement = Prepare(sql, values)) while (statement.Read()) { }
        }

        internal int Scalar(string sql, params object[] values)
        {
            using (var statement = Prepare(sql, values))
            {
                if (!statement.Read()) throw new InvalidDataException("Consulta sem resultado.");
                return statement.Number(0);
            }
        }

        internal void BackupTo(string path)
        {
            using (var destination = new Database(path))
            {
                IntPtr backup = Native.sqlite3_backup_init(destination.Handle, "main", Handle, "main");
                if (backup == IntPtr.Zero)
                    destination.Require(Native.sqlite3_errcode(destination.Handle));
                if (backup == IntPtr.Zero) throw new IOException("Não foi possível iniciar a cópia do banco.");
                int result = Native.sqlite3_backup_step(backup, -1);
                int finish = Native.sqlite3_backup_finish(backup);
                if (result != Native.Done) destination.Require(result);
                destination.Require(finish);
            }
        }

        public void Dispose()
        {
            if (Handle == IntPtr.Zero) return;
            Native.sqlite3_close(Handle);
            Handle = IntPtr.Zero;
        }
    }

    internal sealed class Statement : IDisposable
    {
        private readonly Database db;
        private IntPtr handle;

        internal Statement(Database db, string sql, object[] values)
        {
            this.db = db;
            db.Require(Native.sqlite3_prepare16_v2(db.Handle, sql, -1, out handle, IntPtr.Zero));
            try
            {
                for (int i = 0; i < values.Length; i++)
                {
                    if (values[i] is int)
                        db.Require(Native.sqlite3_bind_int(handle, i + 1, (int)values[i]));
                    else
                    {
                        string text = (string)values[i];
                        db.Require(Native.sqlite3_bind_text16(handle, i + 1, text, text.Length * 2, new IntPtr(-1)));
                    }
                }
            }
            catch { Dispose(); throw; }
        }

        internal bool Read()
        {
            int result = Native.sqlite3_step(handle);
            if (result == Native.Row) return true;
            if (result == Native.Done) return false;
            db.Require(result);
            return false;
        }
        internal string Text(int column)
        {
            return Marshal.PtrToStringUni(Native.sqlite3_column_text16(handle, column),
                Native.sqlite3_column_bytes16(handle, column) / 2);
        }
        internal int Number(int column) { return Native.sqlite3_column_int(handle, column); }
        public void Dispose()
        {
            if (handle == IntPtr.Zero) return;
            Native.sqlite3_finalize(handle);
            handle = IntPtr.Zero;
        }
    }

    internal static class Native
    {
        private const string Library = "winsqlite3.dll";
        private const CallingConvention C = CallingConvention.Cdecl;
        internal const int Row = 100, Done = 101;
        [DllImport(Library, CallingConvention=C, CharSet=CharSet.Unicode, ExactSpelling=true)] internal static extern int sqlite3_open16(string path, out IntPtr db);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_close(IntPtr db);
        [DllImport(Library, CallingConvention=C)] internal static extern IntPtr sqlite3_errmsg16(IntPtr db);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_errcode(IntPtr db);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);
        [DllImport(Library, CallingConvention=C, CharSet=CharSet.Unicode, ExactSpelling=true)] internal static extern int sqlite3_prepare16_v2(IntPtr db, string sql, int length, out IntPtr statement, IntPtr tail);
        [DllImport(Library, CallingConvention=C, CharSet=CharSet.Unicode, ExactSpelling=true)] internal static extern int sqlite3_bind_text16(IntPtr statement, int index, string value, int bytes, IntPtr destructor);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_bind_int(IntPtr statement, int index, int value);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_step(IntPtr statement);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_finalize(IntPtr statement);
        [DllImport(Library, CallingConvention=C)] internal static extern IntPtr sqlite3_column_text16(IntPtr statement, int column);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_column_bytes16(IntPtr statement, int column);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_column_int(IntPtr statement, int column);
        [DllImport(Library, CallingConvention=C, CharSet=CharSet.Ansi, ExactSpelling=true)] internal static extern IntPtr sqlite3_backup_init(IntPtr destination, string destinationName, IntPtr source, string sourceName);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_backup_step(IntPtr backup, int pages);
        [DllImport(Library, CallingConvention=C)] internal static extern int sqlite3_backup_finish(IntPtr backup);
    }
}
