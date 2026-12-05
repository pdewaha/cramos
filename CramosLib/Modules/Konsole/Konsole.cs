using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Terminal.Gui;
using static System.ConsoleColor;

namespace Cramos
{
    public class Konsole : Module //, TextWriter
    {
        public enum TYPE
        {
            CONSOLE, CLUSTER, OUTPUT, TICK
        };

        private KonsoleWriter cout;
        private TextView consoleInput, output, flow, cluster;
        private TableView indicatorsText;
        private Terminal.Gui.Label state, env;
        private FrameView stateForm, outputFrame, clusterFrame;
        //private ScrollView outputView;
        private bool tableInited;
        private SemaphoreSlim semaphore;
        private LimitedLineBuffer outputBuffer;
        private LimitedLineBuffer clusterBuffer;
        private bool pureConsole;
        private bool noInput;
        private bool noUI;

        public Konsole(Cramos pCramos) : base(pCramos)
        {
            this.cout = new KonsoleWriter(this.cramos, this);
            this.tableInited = false;
            this.outputBuffer = new LimitedLineBuffer(250);
            this.clusterBuffer = new LimitedLineBuffer(20);
            this.semaphore = new SemaphoreSlim(1);
            //System.Console.SetOut(this.cout);
        }

        public void setIndicators(Dictionary<string, (double value, double througput)> pValues)
        {
            //      Log.info("INDICATORS", ;
            if (indicatorsText == null || Application.Top==null)
                return;

            Application.MainLoop.Invoke(() =>
            {
                var indicators = pValues.Where(x => x.Value.value > 0).OrderByDescending(x => x.Value.value);

                //indicatorsText.FullRowSelect = String.Join("\n", indicators.Select(x => x.Key + x.Value.value));

                DataTable dt = null;
                if (this.tableInited == false)
                {
                    dt = new DataTable();

                    var counter = dt.Columns.Add("Counter");
                    var value = dt.Columns.Add("Value");
                    var dps = dt.Columns.Add("#/s");

                    var cell = indicatorsText.Style.GetOrCreateColumnStyle(counter);
                    cell.MinWidth = 12;
                    cell.Alignment = TextAlignment.Left;

                    cell = indicatorsText.Style.GetOrCreateColumnStyle(value);
                    cell.MinWidth = 8;
                    cell.Alignment = TextAlignment.Centered;

                    cell = indicatorsText.Style.GetOrCreateColumnStyle(dps);
                    cell.MinWidth = 6;
                    cell.Alignment = TextAlignment.Right;

                    tableInited = true;

                }
                else
                {
                    dt = this.indicatorsText.Table;
                    dt.Rows.Clear();
                }

                foreach (var indi in indicators)
                {
                    /*                if (indi.Key.StartsWith("MessageIn"))
                                        Konsole.info(JsonConvert.SerializeObject(indi.Value));*/

                    dt.Rows.Add(indi.Key, indi.Value.value.R(2, true), indi.Value.througput.R(1));
                }


                /*
                this.indicatorsText.ColorScheme = new ColorScheme()
                {

                    Disabled = Win.ColorScheme.Disabled,
                    HotFocus = Win.ColorScheme.HotFocus,
                    Focus = Win.ColorScheme.Focus,
                    Normal = Application.Driver.MakeAttribute(Color.DarkGray, Color.Black)
                };*/

                this.indicatorsText.Table = dt;




                /*
                ColorScheme cellHighlight = new ColorScheme() 
                { 
                    Normal = Terminal.Gui.Attribute.Make(Color.BrightCyan, Color.DarkGray) 
                };

                bStyle.ColorGetter = (a) => cellHighlight;
                */

                //     this.indicatorsText.Redraw(this.indicatorsText.Bounds);
            });
        }

        async public Task<bool> debug()
        {

            this.requestConfirmation("Cluster buffer depth " + this.clusterBuffer.getDepth() + "\nOutput buffer: "+this.outputBuffer.getDepth());

            return true;
        }

        async public override Task<bool> init()
        {
            this.noInput = (this.cramos is Runner && Cramos.isVisualStudio() == false);// || this.cramos.getOptions().command != null;// || Cramos.isVisualStudio();
            this.noUI = (this.cramos.getOptions().noui || this.cramos is Runner) || this.cramos.getOptions().command != null;
            //this.noInput = this.noInput || Cramos.isVisualStudio();

            if (this.noUI )
            {
                Application.IsMouseDisabled = true;
                return true;
            }
            System.Console.Clear();

            Application.UseSystemConsole = true;
            
            Application.Init();

            var top = Application.Top;

            Colors.Base.Normal = Application.Driver.MakeAttribute(Color.DarkGray, Color.Black);
            //Colors.Base.Focus = Application.Driver.MakeAttribute(Color.Green, Color.Black);


            var mainWindow = new Window("Cramos")
            {
                X = 0,
                Y = 0,
                // By using Dim.Fill(), it will automatically resize without manual intervention
                Width = Dim.Fill(),
                Height = Dim.Fill(),
                Border = new Border() { BorderStyle = BorderStyle.None },

            };

            /*   top.Add(
                   new MenuBar(new MenuBarItem[] {
                       new MenuBarItem("_Help", new MenuItem[]{
                           new MenuItem("_About", "", ()
                                       => MessageBox.Query(50, 5, "About", "Written by Ali Bahraminezhad\nVersion: 0.0001", "Ok"))
                       }) // end of the help menu
                   })
               );


               */

            var consolePrompt = new Terminal.Gui.Label("Ready> ")
            {
                X = 1,
                Y = 1,
                Width = 8,
                Height = 1,
                Enabled = true,
                ColorScheme = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.DarkGray, Color.Gray) },
                CanFocus = false

            };


            consoleInput = new TextView()
            {
                X = 8,
                Y = 1,
                Width = Dim.Fill(),
                Height = 2,
                Multiline = false,
                ColorScheme = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.Black, Color.Gray) }
            };

            consoleInput.Autocomplete.SelectionKey = Key.Space;

            //            consoleInput.Autocomplete.CloseKey = Key.Tab;
            /*    consoleInput.AllowsReturn = true;
                consoleInput.AllowsTab = false;*/

            consoleInput.ClearKeybinding(Command.NewLine);
            /*consoleInput.ClearKeybinding(Command.Tab);
            consoleInput.ClearKeybinding(Command.NextView);
            consoleInput.ClearKeybinding(Command.PreviousView);*/


            //mainWindow.ClearKeybinding(Command.NextView);
            //        Application.Top.ClearKeybinding(Command.NextView);

            //   consoleInput.KeyDown += onEnterHit;




            //console.Add(consoleInput);
            mainWindow.Add(consolePrompt);
            mainWindow.Add(consoleInput);

            consoleInput.DrawContent += ConsoleInput_DrawContent;
            var clusterHeight = 8;
            var indicatorWidth = 35;

            //----------------------------------------------------------------------------------------

            outputFrame = new FrameView("Output")
            {
                X = 0,
                Y = Pos.Bottom(consolePrompt) + 1,
                Width = Dim.Fill() - indicatorWidth,
                Height = Dim.Fill() - 1 - clusterHeight
            };

            /*outputView = new ScrollView()
            {
                X = 0,
                Y = 0,
                Width = Dim.Fill(),
                Height = Dim.Fill(),
                ColorScheme = Colors.TopLevel,
                ContentSize = new Size(200, 14),
                AutoHideScrollBars = false,
                AutoSize = false,
                ShowHorizontalScrollIndicator = false,
                ShowVerticalScrollIndicator = false,
            };
            */
            output = new TextView
            {
                X = 0,
                Y = 0,
                Width = Dim.Fill(),
                Height = Dim.Fill(),
                CanFocus = false,
                ColorScheme = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.Gray, Color.Black) },
               // WordWrap = true,
            };

            /*
            outputView.Add(output);
            outputFrame.Add(outputView);
            mainWindow.Add(outputFrame);
            */

            //outputView.Add(output);
            outputFrame.Add(output);
            mainWindow.Add(outputFrame);

            /*
            var indicatorFrame = new FrameView("Indicators")
            {
                X = Pos.Right(outputFrame),
                Y = Pos.Bottom(consolePrompt)+1,
                Width = Dim.Fill(),
                Height = Dim.Fill()-1
            };

            indicatorsText = new TableView()
            {
                Width = Dim.Fill(),
                Height = Dim.Fill(),                
                CanFocus = false,
            };



            indicatorFrame.Add(indicatorsText);
            mainWindow.Add(indicatorFrame);*/


            indicatorsText = new TableView()
            {
                X = Pos.Right(outputFrame) + 2,
                Y = Pos.Bottom(consolePrompt) + 2,
                Width = indicatorWidth,
                Height = Dim.Fill() - 1,
                CanFocus = false,
                ColorScheme = new ColorScheme()
                {
                    Normal = Application.Driver.MakeAttribute(Color.BrightBlue, Color.Black),
                    Focus = Application.Driver.MakeAttribute(Color.BrightBlue, Color.Black),
                    HotFocus = Application.Driver.MakeAttribute(Color.White, Color.BrightBlue),
                    HotNormal = Application.Driver.MakeAttribute(Color.White, Color.BrightBlue),
                },

                Style = new TableView.TableStyle()
                {
                    AlwaysShowHeaders = false,
                    ExpandLastColumn = true,
                    ShowHorizontalHeaderOverline = false,
                  //  ShowHorizontalScrollIndicators = false,
                    ShowVerticalHeaderLines = false,
                    ShowHorizontalHeaderUnderline = false,
                    ShowVerticalCellLines = false,
                },

            };




            mainWindow.Add(indicatorsText);


            //----------------------------------------------------------------------------------------


            clusterFrame = new FrameView("Cluster")
            {
                X = 0,
                Y = Pos.Bottom(outputFrame),
                Width = Dim.Fill() - indicatorWidth,
                Height = clusterHeight,
            };

            cluster = new TextView
            {
                X = 0,
                Y = 0,
                Width = Dim.Fill(),
                Height = Dim.Fill(),
                CanFocus = false,
                ColorScheme = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.BrightYellow, Color.Black) },
            };

            clusterFrame.Add(cluster);
            mainWindow.Add(clusterFrame);

            /*var flowFrame = new FrameView("Flow")
            {
                X = Pos.Right(clusterFrame),
                Y = Pos.Bottom(indicatorFrame),
                Width = Dim.Fill(),
                Height = 8
            };

            flow = new TextView()
            {
                Width = Dim.Fill(),
                Height = Dim.Fill(),
                CanFocus = false,
            };

            flowFrame.Add(flow);

            mainWindow.Add(flowFrame);
            */
            //----------------------------------------------------------------------------------------


            stateForm = new FrameView()
            {
                X = 0,
                Y = Pos.Bottom(clusterFrame),
                Width = Dim.Fill(),
                Height = 1,
                Border = new Border() { BorderStyle = BorderStyle.None },
            };

            env = new Terminal.Gui.Label
            {
                X = 0,
                Y = 0,
                Width = 12,
                Height = Dim.Fill(),
                Text = "",
                CanFocus = false,
            };

            state = new Terminal.Gui.Label
            {
                X = 0,
                Y = 0,
                Width = Dim.Fill(),
                Height = Dim.Fill(),
                Text = "Retrieving cluster status..",
                CanFocus = false,
                ColorScheme = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.Black, Color.Green) },
            };

            //            clusterStatus.ColorScheme = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.Black, Color.Cyan) };


            stateForm.Add(env);
            stateForm.Add(state);
            mainWindow.Add(stateForm);
            //---------------------------------------------------------------------------------------

            //output.AddKeyBinding(Key.CursorUp, Command.ScrollUp);
            /*
            output.ClearKeybinding(Command.PreviousView);
            output.ClearKeybinding(Command.NextView);
            output.ClearKeybinding(Command.NextViewOrTop);
            output.ClearKeybinding(Command.PreviousViewOrTop);



            outputView.ClearKeybinding(Command.PreviousView);
            outputView.ClearKeybinding(Command.NextView);
            outputView.ClearKeybinding(Command.NextViewOrTop);
            outputView.ClearKeybinding(Command.PreviousViewOrTop);
            outputView.AddKeyBinding(Key.CursorUp, Command.ScrollUp);


            outputFrame.ClearKeybinding(Command.PreviousView);
            outputFrame.ClearKeybinding(Command.NextView);
            outputFrame.ClearKeybinding(Command.NextViewOrTop);
            outputFrame.ClearKeybinding(Command.PreviousViewOrTop);
            //outputFrame.AddKeyBinding(Key.CursorUp, Command.ScrollUp);


            Application.Top.ClearKeybinding(Command.NextView);
            Application.Top.ClearKeybinding(Command.PreviousView);
            Application.Top.ClearKeybinding(Command.NextViewOrTop);
            Application.Top.ClearKeybinding(Command.PreviousViewOrTop);
            Application.Top.AddKeyBinding(Key.Tab, Command.NextView);
            Application.Top.AddKeyBinding(Key.Tab, Command.NextViewOrTop);

            mainWindow.ClearKeybinding(Command.NextView);
            mainWindow.ClearKeybinding(Command.PreviousView);
            mainWindow.ClearKeybinding(Command.NextViewOrTop);
            mainWindow.ClearKeybinding(Command.PreviousViewOrTop);
            mainWindow.AddKeyBinding(Key.Tab, Command.NextView);
            mainWindow.AddKeyBinding(Key.Tab, Command.NextViewOrTop);
            */
            //            mainWindow.AddKeyBinding(Key.Tab, Command.NextView);

            /*
           Application.Top.ClearKeybinding(Command.NextView);
           Application.Top.ClearKeybinding(Command.PreviousView);


            mainWindow.AddKeyBinding(Key.Tab, Command.NextView);


            mainWindow.AddKeyBinding(Key.CursorUp, Command.PageUp);
            Application.Top.AddKeyBinding(Key.CursorUp, Command.PageUp);
            */


              consoleInput.KeyDown += onKey;

          //  outputView.ShowHorizontalScrollIndicator = false;
//            outputView.ShowVerticalScrollIndicator = false;

            top.Add(mainWindow);
             

            return true;
        }

        private void ConsoleInput_DrawContent(Rect obj)
        {
            this.consoleInput.Autocomplete.AllSuggestions = this.mod<Interactive>().GetSuggestions(this.consoleInput.Text.ToString(), 0).ToList();
        }

        public void startInput()
        {
            if (this.noUI && this.noInput == false)
            {
                new Thread(async () =>
                {

                    try
                    {
                        Log.info("KONSOLE", "Enabling user input");

                        while (true)
                        {
                            var command = System.Console.ReadLine();
                            if (command != null && command.Length > 0)
                            {
                                //Log.info("KONSOLE", "Executing (" + command + ")");
                                await this.mod<Interactive>().accept(command);
                                //Log.info("KONSOLE", "Done executing (" + command + ")");
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Log.error("KONSOLE", "Error during read command routines");
                    }

                }).Start();

            }
        }

        public override Task<bool> start()
        {                       
            new Thread(() =>
            {

                try
                {
                    Application.QuitKey = Key.c | Key.CtrlMask;
                 //   Application.AlternateBackwardKey = Key.CursorLeft;
                    //Application.AlternateForwardKey = Key.CursorRight;

                    var closing = false;

                    this.cramos.addTimer("RefreshKonsole", 1000, async () =>
                    {
                        if (closing == false)
                        {
                            if (Application.Top != null)
                                Application.DoEvents();
                        }
                    });


                    Application.Run(Application.Top);
                    closing = true;
                    this.cramos.exit(Exit.CODES.OK, "Exit on user request");
                } catch (Exception e)
                {

                }

            }).Start();
             
            // consoleInput.ClearKeybinding();

            return base.start();
        }
        private int offset;
        private int direction;

        private DateTimeOffset lastKey;

        private void onKey(View.KeyEventEventArgs obj)
        {

            // workaround for double key invocation
            if ((Cramos.RealNow() - lastKey).TotalMilliseconds < 10)
            {
                return;
            }

            lastKey = Cramos.RealNow();

            /*    if (this.consoleInput.Text.ToString().Length > 2)
                    this.consoleInput.Autocomplete.GenerateSuggestions();*/
             
            Application.MainLoop.Invoke(() =>
            {

                var value = obj.KeyEvent.KeyValue;


                var ctrlc = 1073741891;
                var enter = 10;
                

                if (obj.KeyEvent.Key == Key.Esc)
                    consoleInput.Text = "";

                if (obj.KeyEvent.Key == Key.CursorLeft)
                {                    
                    
                    output.CursorPosition = new Point(Math.Max(0, Math.Min(output.CursorPosition.X-40, 999)), output.CursorPosition.Y);
                    
                }

                if (obj.KeyEvent.Key == Key.CursorRight)
                {

                    output.CursorPosition = new Point(Math.Max(0, Math.Min(output.CursorPosition.X + 40, 999)), output.CursorPosition.Y);

                }

                if (obj.KeyEvent.Key == Key.CursorUp)
                {
                    int height = 20;
                    output.GetCurrentHeight(out height);/*
                    offset -= (height + (direction == 1 ? height : 0));
                    offset = Math.Max(0, offset-height);
                    //output.CursorPosition = new Point(0, offset);
                    this.consoleInput.Text = offset.ToString();
                    direction = 0;*/
                    output.CursorPosition = new Point(output.CursorPosition.X, Math.Max(0, output.CursorPosition.Y - height));

                }



                if (obj.KeyEvent.Key == Key.CursorDown)
                {
                    int height = 20;
                    output.GetCurrentHeight(out height);

                    /*
                    offset += height -1+ (direction==1 ? 0 : height);
                    output.CursorPosition = new Point(0, Math.Min(outputBuffer.getDepth() - height, offset));
                    this.consoleInput.Text = offset.ToString();
                    direction = 1;
                    
                    offset = Math.Min(outputBuffer.getDepth(), offset + height);
                    output.ScrollTo(offset);*/
                    /*offset = output.CursorPosition.Y;
                    offset = offset == 0 ? height - 1 : 0;
                    offset = offset + height;
                    var y = Math.Max(0, offset);
                    if (output.CursorPosition.Y < offset)
                        output.CursorPosition = new Point(0, y);
                    */

                    output.CursorPosition = new Point(output.CursorPosition.X, Math.Min(outputBuffer.getDepth(), output.CursorPosition.Y + height));

                    //consoleInput.Text = y.ToString();

                   
                }

                if (value == enter)
                {
                    if (consoleInput.Text.ToString().Length == 0)
                        return;

                    if (this.mod<Interactive>().accept(consoleInput.Text.ToString()).GetAwaiter().GetResult())
                        consoleInput.Text = "";

                    this.mod<Interactive>().resetHistoryPointer();
                }

                if (obj.KeyEvent.Key == Key.F1)
                    this.executeFunctionKey(1);

                if (obj.KeyEvent.Key == Key.F2)
                    this.executeFunctionKey(2);

                if (obj.KeyEvent.Key == Key.F3)
                    this.executeFunctionKey(3);

                if (obj.KeyEvent.Key == Key.F4)
                    this.executeFunctionKey(4);

                if (obj.KeyEvent.Key == Key.F5)
                    this.executeFunctionKey(5);

                if (obj.KeyEvent.Key == Key.F6)
                    this.executeFunctionKey(6);

                if (obj.KeyEvent.Key == Key.F7)
                    this.executeFunctionKey(7);

                if (obj.KeyEvent.Key == Key.F8)
                    this.executeFunctionKey(8);

                if (obj.KeyEvent.Key == Key.F9)
                    this.executeFunctionKey(9);

                if (obj.KeyEvent.Key == Key.F10)
                    this.executeFunctionKey(10);

                if (obj.KeyEvent.Key == Key.F11)
                    this.executeFunctionKey(11);

                if (obj.KeyEvent.Key == Key.F12)
                    this.executeFunctionKey(12);

                /*
                if (value == ctrlc)
                { 
                    Konsole.info("Exiting..");
                    this.cramos.exit(Exit.CODES.OK, "Exiting by user request");
                }
                */
                if (obj.KeyEvent.Key == Key.PageUp)
                {
                    this.consoleInput.Text = this.mod<Interactive>().moveHistoryItemUp();
                }

                if (obj.KeyEvent.Key == Key.PageDown)
                {
                    this.consoleInput.Text = this.mod<Interactive>().moveHistoryItemDown();
                }
            });
        }


        private bool executeFunctionKey(int pKey)
        {
            try
            {
                if (this.cramos.mod<Interactive>().executeFuncKey(pKey).GetAwaiter().GetResult())
                    consoleInput.Text = "";
                else
                    return false;

                this.mod<Interactive>().resetHistoryPointer();

            } catch (Exception e)
            {
                Log.error("KONSOLE", "Error executing function key (" + pKey + ") with message ("+e.Message+")");
            }
            return true;
        }

        public void clearConsole()
        {
            if (Application.Top != null)
            {
                Application.MainLoop.Invoke(() =>
                {
                    //  this.outputView.ContentOffset = new Point(0, 0);
                    output.Text = this.outputBuffer.clear();
                    cluster.Text = this.clusterBuffer.clear();
                });
            }
            else
                System.Console.Clear();
        }


        public void clear()
        {
            //            current.Clear();
        }

        public void setCursor(int x, int y)
        {
            //window.CursorVisible = true;
            //System.Console.SetCursorPosition(x, y);

            //window.PrintAtColor(Red, x, y, "WARNING!", White);
        }

        public void Write(string pContext, string pMessage, TYPE pType = TYPE.OUTPUT, ConsoleColor? pColor = null, bool pNewline = true)
        {
            var channel = output;

            if (pType == TYPE.CLUSTER)
                channel = cluster;


            if (channel == null || Application.Top==null)
            {
                if (pNewline)
                    System.Console.WriteLine(pMessage);
                else
                    System.Console.Write(pMessage);

                return;

            }
                
        
            Application.MainLoop.Invoke(async () =>
            {

                try
                {
                    await this.semaphore.WaitAsync();

                    channel.Text += pMessage + (pNewline ? "\n" : "");

                    if (channel != null && channel.Equals(this.output))
                    {
                        output.Text = this.outputBuffer.Write(pMessage, pNewline);

                        /*  outputView.ContentSize = new Size() { Height = this.outputBuffer.getDepth(), Width = outputView.ContentSize.Width };

                          int height = 20;
                          this.outputView.GetCurrentHeight(out height);
                          var gap = (this.outputBuffer.getDepth() - height);
                          this.outputView.ContentOffset = new Point(0, Math.Min(0, -gap-3));*/

                        output.MoveEnd();

                    }

                    if (channel != null && channel.Equals(this.cluster))
                    {
                        cluster.Text = this.clusterBuffer.Write(pMessage, pNewline);
                        cluster.MoveEnd();
                    }

                    if (Application.Top != null)
                        Application.DoEvents();
                }
                finally
                {
                    semaphore.Release();
                }
            });

        }

        public static void tick(string pSymbol, ConsoleColor? pColor = null)
        {
            Cramos.get().mod<Konsole>().Write("", pSymbol, TYPE.TICK, pColor, false);
        }

        public static void info(/*string pContext,*/ string pMessage, TYPE pType = TYPE.OUTPUT, ConsoleColor? pColor = null)
        {
            Cramos.get().mod<Konsole>().Write("", pMessage, pType, pColor, pMessage.EndsWith("\n") == false);
        }

        public static void debug(string pMessage, TYPE pType = TYPE.OUTPUT, ConsoleColor? pColor = null)
        {
            Cramos.get().mod<Konsole>().Write("", pMessage, pType, pColor, pMessage.EndsWith("\n") == false);
        }


        public override Task close()
        {
            try
            {
                if (Application.Top != null)
                {
                    Application.Top.Clear();
                    Application.Shutdown();
                }

            } catch (Exception e)
            {

            }

            return base.close();
        }

        public bool requestConfirmation(string pMessage, Params pParams = null)
        {


            if (this.mod<Interactive>().confirmCommand == false || Application.Top == null)
                return true;

            var buttons = new List<Button>();
            var result = false;
            var yes = new Button("Yes", true);

            yes.Clicked += () =>
            {
                result = true;
                Application.RequestStop();
            };

            var no = new Button("No", false);
            no.Clicked += () =>
            {
                    //clicked = buttonId;
                result = false;
                Application.RequestStop();
            };

            buttons.Add(yes);
            buttons.Add(no);

            var payload = pMessage + (pParams != null ? "\n\n" + pParams.printContextForConfirmation() : "");

            var sizes = payload.lines();


            Colors.Dialog = new ColorScheme()
            {
                Normal = Application.Driver.MakeAttribute(Color.DarkGray, Color.Black),
                Focus = Application.Driver.MakeAttribute(Color.BrightGreen, Color.Black),
                HotFocus = Application.Driver.MakeAttribute(Color.White, Color.Black),
                HotNormal = Application.Driver.MakeAttribute(Color.White, Color.Black),
            };

            var dialog = new Dialog("Attention", 10 + sizes.maxlength, 6 + sizes.lines, buttons.ToArray());

            dialog.Add(new Terminal.Gui.Label()
            {
                X = 3,
                Y = 1,
                Text = payload,
                ColorScheme = new ColorScheme()
                {
                    Normal = Application.Driver.MakeAttribute(Color.BrightGreen, Color.Black),
                    Focus = Application.Driver.MakeAttribute(Color.BrightGreen, Color.Black),
                    HotFocus = Application.Driver.MakeAttribute(Color.White, Color.Green),
                    HotNormal = Application.Driver.MakeAttribute(Color.White, Color.Green),
                }
            });

            Application.Run(dialog);

            return result;
        }

        public void drawState(ClusterState pData)
        {
            if (Application.Top == null)
                return;

            Application.MainLoop.Invoke(() =>
            {
                //Konsole.state.Clear();

                var text = " ";
                text += ("Host [" + this.cramos.getMachine() + "]").PadRight(20);
                if (this.cramos.getLabel() != null)
                    text += (" [" + this.cramos.getLabel() + "]").PadRight(15);

                text += (this.cramos.GetType().Name + " [" + pData.env.ToString() + "]").PadRight(20);


                text += "Nodes " + pData.nodes.ToString().PadRight(15);
                text += Utils.memPretty(pData.memused).PadRight(15);
                text += pData.datapointsdps.R(0) + " dp/s".PadRight(15);
                text += pData.messagesdps.R(0) + " msgs/s".PadRight(15);

                if (Application.Top == null)
                {
                    //Log.info("KONSOLE", text);
                    return;
                }


                var color = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.Black, Color.Green) };

                if (pData.env == Cramos.ENV.LAB)
                    color = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.Black, Color.BrightYellow) };

                if (pData.env == Cramos.ENV.PROD)
                    color = new ColorScheme() { Normal = Application.Driver.MakeAttribute(Color.Black, Color.Red) };

                state.ColorScheme = color;
                state.Text = text;
            });
        }

    }
}

