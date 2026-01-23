using System.Text;

namespace SharpASM6;

public class Program
{
    const string mathy = "!^&|+-*/%()<>=,";
    const int WHOLEEXP = 0;
    const int ORORP = 1;
    const int ANDANDP = 2;
    const int ORP = 3;
    const int XORP = 4;
    const int ANDP = 5;
    const int EQCOMPARE = 7;
    const int COMPARE = 7;
    const int SHIFT = 8;
    const int PLUSMINUS = 9;
    const int MULDIV = 10;
    const int UNARY = 11;//precedence levels

    //operators
    const int NOOP = 0;
    const int EQUAL = 1;
    const int NOTEQUAL = 2;
    const int GREATER = 3;
    const int GREATEREQ = 4;
    const int LESS = 5;
    const int LESSEQ = 6;
    const int PLUS = 7;
    const int MINUS = 8;
    const int MUL = 9;
    const int DIV = 10;
    const int MOD = 11;
    const int AND = 12;
    const int XOR = 13;
    const int OR = 14;
    const int ANDAND = 15;
    const int OROR = 16;
    const int LEFTSHIFT = 17;
    const int RIGHTSHIFT = 18;//all operators                                                                                                                                                                                   //get operator from str and advance str

    const string OutOfRange = "Value out of range.";
    const string NotANumber = "Not a number.";
    const string UnknownLabel = "Unknown label.";
    const string Illegal = "Illegal instruction.";
    const string Incomplete = "Incomplete expression.";
    const string LabelDefined = "Label already defined.";
    const string MissingOperand = "Missing operand.";
    const string DivZero = "Divide by zero.";
    const string BadAddr = "Can't determine address.";
    const string NeedName = "Need a name.";
    const string CantOpen = "Can't open file.";
    const string ExtraENDM = "ENDM without MACRO.";
    const string ExtraENDR = "ENDR without REPT.";
    const string ExtraENDE = "ENDE without ENUM.";
    const string RecurseMACRO = "Recursive MACRO not allowed.";
    const string RecurseEQU = "Recursive EQU not allowed.";
    const string NoENDIF = "Missing ENDIF.";
    const string NoENDM = "Missing ENDM.";
    const string NoENDR = "Missing ENDR.";
    const string NoENDE = "Missing ENDE.";
    const string IfNestLimit = "Too many nested IFs.";
    const string whitesp = " \t\r\n:";    //treat ":" like whitespace (for labels)
    const string whitesp2 = " \t\r\n\"";  //(used for filename processing)

    const int ACC = 0;
    const int IMM = 1;
    const int IND = 2;
    const int INDX = 3;
    const int INDY = 4;
    const int ZPX = 5;
    const int ZPY = 6;
    const int ABSX = 7;
    const int ABSY = 8;
    const int ZP = 9;
    const int ABS = 10;
    const int REL = 11;
    const int IMP = 12;

    const uint NOORIGIN = 0xc0000000;//nice even number so aligning works before origin is defined
    const int INITLISTSIZE = 128;//initial label list size
    const int BUFFSIZE = 8192;//file buffer (inputbuff, outputbuff) size
    const int WORDMAX = 128;     //used with getword()
    const int LINEMAX = 2048;//plenty of room for nested equates
    const int MAXPASSES = 7;//# of tries before giving up
    const int IFNESTS = 32;//max nested IF levels
    const int DEFAULTFILLER = 0; //default fill value
    const int LABEL = 0;
    const int VALUE = 1;
    const int EQUATE = 2;
    const int MACRO = 3;
    const int RESERVED = 4;

    //LABEL: known address
    //VALUE: defined with '='
    //EQUATE: made with EQU
    //MACRO: macro (duh)
    //RESERVED: reserved word
    public class Label
    {
        public string? name;             //label name
        public int value;              //PC (label), value (equate), param count (macro), funcptr (reserved)
        public string? line;             //for macro or equate, also used to mark unknown label
                                         //*next:text->*next:text->..
                                         //for macros, the first <value> lines hold param names
                                         //for opcodes (reserved), this holds opcode definitions, see initlabels
        public int type;               //labeltypes enum (see above)
        public int used;               //for EQU and MACRO recursion check
        public int pass;               //when label was last defined
        public int scope;              //where visible (0=global, nonzero=local)
        public Label? link;             //labels that share the same name (local labels) are chained together
    }

    static readonly int[] opsize = [0, 1, 2, 1, 1, 1, 1, 2, 2, 1, 2, 1, 0];
    static readonly char[] ophead = ['\0', '#', '(', '(', '(', '\0', '\0', '\0', '\0', '\0', '\0', '\0', '\0'];
    static readonly string[] optail = ["A", "", ")", ",X)", "),Y", ",X", ",Y", ",X", ",Y", "", "", "", ""];
    static readonly byte[] brk = [0x00, IMM, 0x00, ZP, 0x00, IMP, 0xff];
    static readonly byte[] ora = [0x09, IMM, 0x01, INDX, 0x11, INDY, 0x15, ZPX, 0x1d, ABSX, 0x19, ABSY, 0x05, ZP, 0x0d, ABS, 0xff];
    static readonly byte[] asl = [0x0a, ACC, 0x16, ZPX, 0x1e, ABSX, 0x06, ZP, 0x0e, ABS, 0x0a, IMP, 0xff];
    static readonly byte[] php = [0x08, IMP, 0xff];
    static readonly byte[] bpl = [0x10, REL, 0xff];
    static readonly byte[] clc = [0x18, IMP, 0xff];
    static readonly byte[] jsr = [0x20, ABS, 0xff];
    static readonly byte[] and = [0x29, IMM, 0x21, INDX, 0x31, INDY, 0x35, ZPX, 0x3d, ABSX, 0x39, ABSY, 0x25, ZP, 0x2d, ABS, 0xff];
    static readonly byte[] bit = [0x24, ZP, 0x2c, ABS, 0xff];
    static readonly byte[] rol = [0x2a, ACC, 0x36, ZPX, 0x3e, ABSX, 0x26, ZP, 0x2e, ABS, 0x2a, IMP, 0xff];
    static readonly byte[] plp = [0x28, IMP, 0xff];
    static readonly byte[] bmi = [0x30, REL, 0xff];
    static readonly byte[] sec = [0x38, IMP, 0xff];
    static readonly byte[] rti = [0x40, IMP, 0xff];
    static readonly byte[] eor = [0x49, IMM, 0x41, INDX, 0x51, INDY, 0x55, ZPX, 0x5d, ABSX, 0x59, ABSY, 0x45, ZP, 0x4d, ABS, 0xff];
    static readonly byte[] lsr = [0x4a, ACC, 0x56, ZPX, 0x5e, ABSX, 0x46, ZP, 0x4e, ABS, 0x4a, IMP, 0xff];
    static readonly byte[] pha = [0x48, IMP, 0xff];
    static readonly byte[] jmp = [0x6c, IND, 0x4c, ABS, 0xff];
    static readonly byte[] bvc = [0x50, REL, 0xff];
    static readonly byte[] cli = [0x58, IMP, 0xff];
    static readonly byte[] rts = [0x60, IMP, 0xff];
    static readonly byte[] adc = [0x69, IMM, 0x61, INDX, 0x71, INDY, 0x75, ZPX, 0x7d, ABSX, 0x79, ABSY, 0x65, ZP, 0x6d, ABS, 0xff];
    static readonly byte[] ror = [0x6a, ACC, 0x76, ZPX, 0x7e, ABSX, 0x66, ZP, 0x6e, ABS, 0x6a, IMP, 0xff];
    static readonly byte[] pla = [0x68, IMP, 0xff];
    static readonly byte[] bvs = [0x70, REL, 0xff];
    static readonly byte[] sei = [0x78, IMP, 0xff];
    static readonly byte[] sta = [0x81, INDX, 0x91, INDY, 0x95, ZPX, 0x9d, ABSX, 0x99, ABSY, 0x85, ZP, 0x8d, ABS, 0xff];
    static readonly byte[] sty = [0x94, ZPX, 0x84, ZP, 0x8c, ABS, 0xff];
    static readonly byte[] stx = [0x96, ZPY, 0x86, ZP, 0x8e, ABS, 0xff];
    static readonly byte[] dey = [0x88, IMP, 0xff];
    static readonly byte[] txa = [0x8a, IMP, 0xff];
    static readonly byte[] bcc = [0x90, REL, 0xff];
    static readonly byte[] tya = [0x98, IMP, 0xff];
    static readonly byte[] txs = [0x9a, IMP, 0xff];
    static readonly byte[] ldy = [0xa0, IMM, 0xb4, ZPX, 0xbc, ABSX, 0xa4, ZP, 0xac, ABS, 0xff];
    static readonly byte[] lda = [0xa9, IMM, 0xa1, INDX, 0xb1, INDY, 0xb5, ZPX, 0xbd, ABSX, 0xb9, ABSY, 0xa5, ZP, 0xad, ABS, 0xff];
    static readonly byte[] ldx = [0xa2, IMM, 0xb6, ZPY, 0xbe, ABSY, 0xa6, ZP, 0xae, ABS, 0xff];
    static readonly byte[] tay = [0xa8, IMP, 0xff];
    static readonly byte[] tax = [0xaa, IMP, 0xff];
    static readonly byte[] bcs = [0xb0, REL, 0xff];
    static readonly byte[] clv = [0xb8, IMP, 0xff];
    static readonly byte[] tsx = [0xba, IMP, 0xff];
    static readonly byte[] cpy = [0xc0, IMM, 0xc4, ZP, 0xcc, ABS, 0xff];
    static readonly byte[] cmp = [0xc9, IMM, 0xc1, INDX, 0xd1, INDY, 0xd5, ZPX, 0xdd, ABSX, 0xd9, ABSY, 0xc5, ZP, 0xcd, ABS, 0xff];
    static readonly byte[] dec = [0xd6, ZPX, 0xde, ABSX, 0xc6, ZP, 0xce, ABS, 0xff];
    static readonly byte[] iny = [0xc8, IMP, 0xff];
    static readonly byte[] dex = [0xca, IMP, 0xff];
    static readonly byte[] bne = [0xd0, REL, 0xff];
    static readonly byte[] cld = [0xd8, IMP, 0xff];
    static readonly byte[] cpx = [0xe0, IMM, 0xe4, ZP, 0xec, ABS, 0xff];
    static readonly byte[] sbc = [0xe9, IMM, 0xe1, INDX, 0xf1, INDY, 0xf5, ZPX, 0xfd, ABSX, 0xf9, ABSY, 0xe5, ZP, 0xed, ABS, 0xff];
    static readonly byte[] inc = [0xf6, ZPX, 0xfe, ABSX, 0xe6, ZP, 0xee, ABS, 0xff];
    static readonly byte[] inx = [0xe8, IMP, 0xff];
    static readonly byte[] nop = [0xea, IMP, 0xff];
    static readonly byte[] beq = [0xf0, REL, 0xff];
    static readonly byte[] sed = [0xf8, IMP, 0xff];

    readonly int[] prec = [WHOLEEXP, EQCOMPARE, EQCOMPARE, COMPARE, COMPARE, COMPARE, COMPARE, PLUSMINUS, PLUSMINUS, MULDIV, MULDIV, MULDIV, ANDP, XORP, ORP, ANDANDP, ORORP, SHIFT, SHIFT];//precedence of each operator

    static readonly (string, byte[])[] rsvdlist = {		 //all reserved words
		("BRK",brk),
        ("PHP",php),
        ("BPL",bpl),
        ("CLC",clc),
        ("JSR",jsr),
        ("PLP",plp),
        ("BMI",bmi),
        ("SEC",sec),
        ("RTI",rti),
        ("PHA",pha),
        ("BVC",bvc),
        ("CLI",cli),
        ("RTS",rts),
        ("PLA",pla),
        ("BVS",bvs),
        ("SEI",sei),
        ("DEY",dey),
        ("BCC",bcc),
        ("TYA",tya),
        ("LDY",ldy),
        ("TAY",tay),
        ("BCS",bcs),
        ("CLV",clv),
        ("CPY",cpy),
        ("INY",iny),
        ("BNE",bne),
        ("CLD",cld),
        ("CPX",cpx),
        ("INX",inx),
        ("BEQ",beq),
        ("SED",sed),
        ("ORA",ora),
        ("AND",and),
        ("EOR",eor),
        ("ADC",adc),
        ("STA",sta),
        ("LDA",lda),
        ("CMP",cmp),
        ("SBC",sbc),
        ("ASL",asl),
        ("ROL",rol),
        ("LSR",lsr),
        ("ROR",ror),
        ("TXA",txa),
        ("TXS",txs),
        ("LDX",ldx),
        ("TAX",tax),
        ("TSX",tsx),
        ("DEX",dex),
        ("NOP",nop),
        ("BIT",bit),
        ("JMP",jmp),
        ("STY",sty),
        ("STX",stx),
        ("DEC",dec),
        ("INC",inc),
    };
    Label findlabel(string s) { return null; }
    void initlabels() { }
    Label? newlabel()
    {
        return null;
    }
    int eatchar(ref string str, char c)
    {
        if (c != 0)
        {
            str = str.TrimStart();      //eatwhitespace
            if (str.Length > 0 && str[0] == c)
            {
                str = str[1..];
                return 1;
            }
            else
                return 0;
        }
        return 1;
    }

    string strtok(string s, string delim)
    {
        int i = 0;
        while (i < s.Length && delim.IndexOf(s[i]) < 0)
        {
            i++;
        }
        return s[..i];
    }
    int Hexify(char i)
    {
        if (i >= '0' && i <= '9')
        {
            return i - '0';
        }
        else if (i >= 'a' && i <= 'f')
        {
            return i - ('a' - 10);
        }
        else if (i >= 'A' && i <= 'F')
        {
            return i - ('A' - 10);
        }
        else
        {
            errmsg = NotANumber;
            return 0;
        }
    }

    string getword(ref string s, bool mcheck)
    {
        var result = "";
        s = s.TrimStart();
        int i = s.IndexOfAny(whitesp.ToCharArray());
        if (i >= 0)
        {
            result = s[..i];
            s = s[(i + 1)..].TrimStart();
        }
        if (mcheck)
        {
            s = strtok(s, mathy);
        }
        if (s[0] == ':') s = s[1..];//cheesy fix for rept/macro listing

        return result;
    }
    int getvalue(ref string s)
    {

        return 0;

    }
    int getoperator(ref string s) { return 0; }
    int eval(ref string s, int type) { return 0; }
    Label? getreserved(ref string s) { return null; }
    int getlabel(string t, ref string s) { return 0; }
    void processline(string s, string t, int i) { }
    void listline(string s, string t) { }
    void endlist() { }
    void opcode(Label label, ref string s) { }
    void org(Label label, ref string s) { }
    void _base(Label label, ref string s) { }
    void pad(Label label, ref string s) { }
    void equ(Label label, ref string s) { }
    void equal(Label label, ref string s) { }
    void nothing(Label label, ref string s) { }
    void include(Label label, ref string s) { }
    void incbin(Label label, ref string s) { }
    void dw(Label label, ref string s) { }
    void db(Label label, ref string s) { }
    void hex(Label label, ref string s) { }
    void dsw(Label label, ref string s) { }
    void dsb(Label label, ref string s) { }
    void align(Label label, ref string s) { }
    void _if(Label label, ref string s) { }
    void ifdef(Label label, ref string s) { }
    void ifndef(Label label, ref string s) { }
    void elseif(Label label, ref string s) { }
    void _else(Label label, ref string s) { }
    void endif(Label label, ref string s) { }
    void macro(Label label, ref string s) { }
    void endm(Label label, ref string s) { }
    void endr(Label label, ref string s) { }
    void rept(Label label, ref string s) { }
    void _enum(Label label, ref string s) { }
    void ende(Label label, ref string s) { }
    void fillval(Label label, ref string s) { }
    void expandmacro(Label label, ref string s, int k, string t) { }
    void expandrept(int t, string s) { }

    delegate void Function(Label label, ref string s);
    readonly (string, Function)[]? macrolist;
    private readonly StringBuilder tmpstr = new();   //all purpose big string

    Label FirstLabel = new()
    {           //'$' label
        name = "$",//*name
        value = 0,//value
        line = "1",//*line
        type = VALUE,//type
        used = 0,//used
        pass = 0,//pass
        link = null//link
    };

    int pass = 0;
    int scope;//current scope, 0=global
    int nextscope;//next nonglobal scope (increment on each new block of localized code)
    int lastchance = 0;//set on final attempt
    int needanotherpass;//still need to take care of some things..
    int error = 0;//hard error (stop assembly after this pass)
    readonly List<string> makemacro = [];//(during macro creation) where next macro line will go.  1 to skip past macro
    readonly List<string> makerept = [];//like makemacro.. points to end of string chain
    int reptcount = 0;//counts rept statements during rept string storage
    int iflevel = 0;//index into ifdone[],skipline[]
    readonly List<int> ifdone = [];//nonzero if current IF level has been true
    readonly List<int> skipline = [];//1 on an IF statement that is false
    string? errmsg;
    string? inputfilename;
    string? outputfilename;
    string? listfilename;
    int verboselisting;//expand REPT loops in listing
    string? listerr;//error message for list file
    Label? labelhere;//points to the label being defined on the current line (for EQU, =, etc)
    TextWriter? listfile;
    TextWriter? outputfile;
    readonly byte[] outputbuff = new byte[BUFFSIZE];
    readonly byte[] inputbuff = new byte[BUFFSIZE];
    int outcount;//bytes waiting in outputbuff
    List<Label> labellist = [];  //array of label pointers (list starts from center and grows outward)
    int labels;//# of labels in labellist
    int maxlabels;//max # of labels labellist can hold
    int labelstart;//index of first label
    int labelend;//index of last label
    Label? lastlabel;//last label created
    int nooutput = 0;//supress output (use with ENUM)
    int defaultfiller;//default fill value
                      //-------------------------------------------------------
                      //parsing functions
                      //-------------------------------------------------------

    public Program()
    {
        macrolist = [		 //all directives
        ("IF",_if),
        ("ELSEIF",elseif),
        ("ELSE",_else),
        ("ENDIF",endif),
        ("IFDEF",ifdef),
        ("IFNDEF",ifndef),
        ("=",equal),
        ("EQU",equ),
        ("ORG",org),
        ("BASE",_base),
        ("PAD",pad),
        ("INCLUDE",include),
        ("INCSRC",include),
        ("INCBIN",incbin),
        ("BIN",incbin),
        ("HEX",hex),
        ("WORD",dw),
        ("DW",dw),
        ("DCW",dw),
        ("DC.W",dw),
        ("BYTE",db),
        ("DB",db),
        ("DCB",db),
        ("DC.B",db),
        ("DSW",dsw),
        ("DS.W",dsw),
        ("DSB",dsb),
        ("DS.B",dsb),
        ("ALIGN",align),
        ("MACRO",macro),
        ("REPT",rept),
        ("ENDM",endm),
        ("ENDR",endr),
        ("ENUM",_enum),
        ("ENDE",ende),
        ("FILLVALUE",fillval)
     ];
    }


    static void ShowHelp()
    {
        Console.WriteLine("SharpASM6 v1.4\n");
        Console.WriteLine("Usage:  SharpASM6 [-options] sourcefile [outputfile] [listfile]\n");
        Console.WriteLine("    -?          show this help");
        Console.WriteLine("    -l          create listing");
        Console.WriteLine("    -L          create verbose listing (expand REPT, MACRO)");
        Console.WriteLine("    -d<name>    define symbol\n");
        Console.WriteLine("See README.TXT for more info.");
    }
    public static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            ShowHelp();
        }
    }
}
