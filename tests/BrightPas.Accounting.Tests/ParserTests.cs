namespace BrightPas.Accounting.Tests;

public class ParserTests
{
    [Theory]
    [InlineData("$1,234.50", 1234.50)]
    [InlineData("(45.00)", -45)]
    [InlineData("45.00-", -45)]
    [InlineData("45.00 DR", -45)]
    [InlineData("-45.00", -45)]
    [InlineData("+7.10", 7.10)]
    public void Amounts(string s, double v) => Assert.Equal((decimal)v, Csv.Amount(s));

    [Theory]
    [InlineData("Date,Unique Id,Tran Type,Cheque Number,Payee,Memo,Amount\n2026/05/13,1,D/D,,POWER CO,ref 1,-45.10\n2026/05/14,2,CREDIT,,ACME,INV 7,100.00", -4510, "POWER CO ref 1")]
    [InlineData("Created date / time : 01 June 2026\nBank 12; Branch 3000\nFrom date 20260501\n\nDate,Unique Id,Tran Type,Cheque Number,Payee,Memo,Amount\n2026/05/13,1,D/D,,\"POWER, CO\",ref 1,-45.10\n2026/05/14,2,C,,A,B,5.00", -4510, "POWER, CO ref 1")]
    [InlineData("Date,Details,Debit,Credit,Balance\n13/05/2026,POWER CO,45.10,,100.00\n02/06/2026,ACME,,100.00,200.00", -4510, "POWER CO")]
    [InlineData("13-05-26,POWER CO ,-45.10\n14-05-26,ACME THING,100.00", -4510, "POWER CO")]
    [InlineData("Transaction Date;Amount;Description\n05/13/2026;-45.10;POWER CO\n05/02/2026;3.00;X", -4510, "POWER CO")]
    public void Bank_csv_layouts(string csv, long cents, string text)
    {
        var f = StatementParser.Parse(csv); Assert.Equal(2, f.Lines.Count); Assert.Equal((new DateOnly(2026, 5, 13), cents, text), (f.Lines[0].Date, f.Lines[0].Amount, f.Lines[0].Description));
    }

    [Fact]
    public void Ofx_and_qif()
    {
        var o = StatementParser.Parse("OFXHEADER:100\n<OFX><BANKTRANLIST><STMTTRN><TRNTYPE>DEBIT<DTPOSTED>20260513120000<TRNAMT>-45.10<FITID>A1<NAME>POWER &amp; CO<MEMO>May</STMTTRN><STMTTRN><DTPOSTED>20260514<TRNAMT>10.00<FITID>A2<NAME>X</STMTTRN></BANKTRANLIST></OFX>"); Assert.Equal(2, o.Lines.Count); Assert.Equal(new(new(2026, 5, 13), "POWER & CO May", null, -4510, "A1"), o.Lines[0]);
        var q = StatementParser.Parse("!Type:Bank\nD13/05/2026\nT-45.10\nPPOWER CO\n^\nD14/05'26\nT1,000.00\nPACME\n^\n"); Assert.Equal([-4510L, 100000L], q.Lines.Select(l => l.Amount)); Assert.Equal(new DateOnly(2026, 5, 14), q.Lines[1].Date);
    }

    private static ReceiptFields Read(string s, params KnownSupplier[] known) => ReceiptParser.Parse(s, known, 1500, new(2026, 6, 15));

    [Fact]
    public void Till_receipt()
    {
        var r = Read("ANCHOR HARDWARE NELSON\n12 Port Road\nPh 03 555 0100\nTAX INVOICE\nGST No: 49-091-850\n13/05/26 10:42\nScrews 12.50\nTimber glue 22.00\nSUBTOTAL 34.50\nTOTAL $34.50\nEFTPOS 34.50\nGST included 4.50\nCHANGE 0.00");
        Assert.Equal(("ANCHOR HARDWARE NELSON", new DateOnly(2026, 5, 13), 3450L, 450L, "49091850"), (r.Supplier, r.Date, r.Total, r.Gst, r.GstNumber)); Assert.Equal(["supplier"], r.Check);
    }

    [Fact]
    public void Supplier_bill_with_known_gst_number()
    {
        var r = Read("Tax Invoice\nSouthern Timber\nInvoice Number: ST-4471\nInvoice Date: 1 May 2026\nDue Date: 20 June 2026\nGST Reg 49 091 850\nTotal excl GST 1,000.00\nGST 15% 150.00\nTotal incl GST $1,150.00\nAmount due 1,150.00", new KnownSupplier(7, "Southern Timber Supplies Ltd", "49-091-850"));
        Assert.Equal((7, "ST-4471", new DateOnly(2026, 5, 1), new DateOnly(2026, 6, 20), 115000L, 15000L), (r.ContactId, r.InvoiceNumber, r.Date, r.DueDate, r.Total, r.Gst)); Assert.Empty(r.Check);
    }

    [Fact]
    public void Misreads_and_gaps_are_flagged_not_guessed()
    {
        var r = Read("COPPER KETTLE\nTOTAL $l2.5O\n"); Assert.Equal(1250, r.Total); Assert.Null(r.Gst); Assert.Null(r.Date); Assert.Contains("gst", r.Check); Assert.Contains("date", r.Check); Assert.Null(Read("").Total);
    }

    [Theory]
    [InlineData("49091850", true)]
    [InlineData("35901981", true)]
    [InlineData("49098576", true)]
    [InlineData("136410132", true)]
    [InlineData("136410133", false)]
    [InlineData("9125568", false)]
    public void Ird_numbers(string n, bool ok) => Assert.Equal(ok, ReceiptParser.ValidIrd(n));

    [Fact] public void Csv_exports_cannot_run_as_formulas() => Assert.Contains("'=1+1", Csv.Write([["=1+1", 5m]]));
}
