using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace WindowsFormsApp6
{
    public partial class Form1 : Form
    {
        Point MousePrevPoint; //Сохраняем точку при нажатии мышкой
        Point MouseCurrentPoint; //Сохраняем точку при отжатии/перемещении мышки
        bool IsLeftMousePressed = false; //Зажата ли клавиша мышки
        List<GraphObject> CopiedFigures = new List<GraphObject>(); //Список скопированных объектов
        List<GraphObject> SelectedFigures = new List<GraphObject>(); //Список выбранных объектов
        Color fill = Color.Empty;
        Color thickness = Color.Black; //Цвет обводки(контура) по умолчанию
        MyPoint? SelectPoint = null; //Точка, которую мы сейчас выбрали
        Point? SelectedAreaPoint = null; //Выбранная точка отдельного прямоугольника выделителя
        Point[] SelectAreaPoints = new Point[] { };
        List<PointF> RelativelyCoords = new List<PointF>();
        //структура для точки, состоит из переменных x,y и ID.
        public struct MyPoint
        {
            private int x; //координата x
            private int y; //координата y
            private int id; //Айди данной точки, статичен
            private GraphObject vobject; //Ссылка на векторный объект, которому принадлежит данная точка

            //Конструктор создания
            public MyPoint(int x, int y, int id, GraphObject vobject)
            {
                this.x = x;
                this.y = y;
                this.id = id;
                this.vobject = vobject;
            }
            //геттер и сеттер переменной x
            public int X
            {
                get
                {
                    return x;
                }
                set
                {
                    x = value;
                }
            }

            public int Y
            {
                get
                {
                    return y;
                }
                set
                {
                    y = value;
                }
            }
            //геттер переменной id
            public int ID
            {
                get
                {
                    return id;
                }
            }

            //геттер переменной vobject
            public GraphObject VObject
            {
                get
                {
                    return vobject;
                }
            }

            public Point ConvertToPoint()
            {
                return new Point(X, Y);
            }
        }

        public static class Vector
        {
            //Статичный список узлов с точками
            private static List<MyPoint> points = new List<MyPoint>();
            private static List<GraphObject> figures = new List<GraphObject>();
            public static int IDS = 0;

            //Получаем точку по ID
            //На вход подается id.
            //Используется алгоритм двоичного поиска
            public static MyPoint? FindPbyID(int id)
            {
                int p = 0, q = points.Count - 1, CenterIndex = points.Count / 2; //Края проверки
                MyPoint center = points[CenterIndex]; //Делим длину списка пополам
                if (center.ID == id) return center;
                if (center.ID > id) q = CenterIndex - 1; // Если айди больше чем искомый, сдвигаем правый край проверки
                else p = CenterIndex + 1; //иначе сдвигаем левый край проверки
                while (p <= q) //пока левый край меньше или равен правому
                {
                    CenterIndex = (p + q) / 2; //меняем центр
                    center = points[CenterIndex]; //берем новый центр
                    if (center.ID == id) return center; //проверяем на соответствие
                    if (center.ID > id) q = CenterIndex - 1; // Если айди больше чем искомый, сдвигаем правый край проверки
                    else p = CenterIndex + 1; //иначе сдвигаем левый край проверки
                }
                return null;
            }

            //Добавляем точку в конец
            public static void AddP(MyPoint? point)
            {
                if (point.HasValue) //Проверяем, есть ли точка
                {
                    points.Add(point.Value);
                }
            }

            public static void RemoveP(MyPoint? point)
            {
                if (point.HasValue) //Проверяем, есть ли точка
                {
                    if (!points.Contains(point.Value)) return; //Если такой точки нет в списке, удалять нечего
                    points.Remove(point.Value); //Удаляем
                }
            }

            //Изменить координаты уже существующей точки
            //На вход подается новый x, y, сама точка
            public static void SetCoordsP(int x, int y, MyPoint? point)
            {
                if (point.HasValue) //Проверяем, есть ли точка
                {
                    if (!points.Contains(point.Value)) return; //Если такой точки нет в списке, мы не можем поменять ей координаты
                    MyPoint p = point.Value;
                    int index = points.IndexOf(p); //Получаем индекс точки
                    p.X = x;
                    p.Y = y; //Приравниваем y
                    points[index] = p; //Т.к. структуры при приравнивании делают полное копирование и не имеют ссылок, нам нужно назначить на этот индекс переменную с новыми точками
                }
            }

            public static List<MyPoint> VPoints
            {
                get
                {
                    return points;
                }
            }

            public static void AddNewFigure(GraphObject figure)
            {
                figures.Add(figure);
            }

            public static List<GraphObject> GetAllFigures()
            {
                return figures;
            }
        }
        public abstract class GraphObject
        {
            protected float thickness = 1f;
            protected Color thicknessColor = Color.Black;
            protected int[] PointsIDs; //Массив, в котором будут храниться все точки графического объекта

            public abstract void Draw(Graphics g); //Функция отрисовки

            public abstract void Select(Graphics g); //Функция, которую нужно вызывать когда мы выбрали данный объект

            public abstract void DrawSelectArea(Graphics g);

            public abstract void RecalculateCenter(); //Пересчет центра

            public void Remove() //Удаление векторного объекта
            {
                for (int i = 0; i < PointsIDs.Length; i++)
                {
                    Vector.RemoveP(Vector.FindPbyID(PointsIDs[i])); //Удаляем точки
                }
                Vector.GetAllFigures().Remove(this);
            }

            public abstract GraphObject Clone(int dx, int dy); //Клонирование данного объекта, передается смещение по x и y

            //геттер и сеттер переменной thickness
            public float Thickness
            {
                get
                {
                    return thickness;
                }
                set
                {
                    thickness = value;
                }
            }


            //геттер и сеттер переменной thicknessColor
            public Color ThicknessColor
            {
                get
                {
                    return thicknessColor;
                }
                set
                {
                    thicknessColor = value;
                }
            }

            public int[] GetPointsIDs()
            {
                return PointsIDs;
            }
        }

        public abstract class Figure : GraphObject
        {
            protected Color color = Color.Empty; //Цвет фигуры

            public Color Color
            {
                get
                {
                    return color;
                }
                set
                {
                    color = value;
                }
            }
        }

        public static class SettingsAndModes
        {
            //Чтобы было проще, сделаем режим в виде Enum-ов
            public enum EditorMode
            {
                Cursor,
                Line,
                Circle,
                Rectangle,
            }

            //Режим курсора в виде Enum
            public enum CursorMode
            {
                Select,
                MovePoint,
                MoveFigure,
                Transform
            }

            public static EditorMode Mode = EditorMode.Cursor;
            public static CursorMode CMode = CursorMode.Select; //Мод курсора
            public static Color EditLineColor = Color.BlueViolet; //Цвет обводки выделенной фигуры/линии
            public static Color EditPointColor = Color.BlueViolet; //Цвет точки для выделения
            public static Color CenterPointColor = Color.BlueViolet; //Цвет центральной точки любого объекта
            public const int Eps = 5; //Радиус, в котором мы будем искать, на какую точку нажал пользователь
        }
        //Класс линии, наследуется от класса графический объект (GraphObject)
        public class Line : GraphObject
        {
            public Line(float thickness, Color color, Point[] Points)
            {
                this.thickness = thickness; //Толщина линии
                this.thicknessColor = color;
                PointsIDs = new int[3]; //Мы храним 3 точки, первую, центр и последнюю
                for (int i = 0; i < PointsIDs.Length; i++) //Перебираем список точек
                {
                    MyPoint mypoint = new MyPoint(Points[i].X, Points[i].Y, Vector.IDS++, this);
                    Vector.AddP(mypoint); //Добавляем точку в общий список
                    PointsIDs[i] = mypoint.ID;
                }
            }

            public override void Draw(Graphics g)
            {
                MyPoint? begin = Vector.FindPbyID(PointsIDs[0]);
                MyPoint? end = Vector.FindPbyID(PointsIDs[1]); //последняя точка
                if (begin == null || end == null) return; //если точек нет, не рисуем
                g.DrawLine(new Pen(thicknessColor, thickness), begin.Value.ConvertToPoint(), end.Value.ConvertToPoint());
            }

            public override void Select(Graphics g) 
            {
                MyPoint? begin = Vector.FindPbyID(PointsIDs[0]);
                MyPoint? end = Vector.FindPbyID(PointsIDs[1]); //последняя точка
                if (begin == null || end == null) return; //если точек нет, не рисуем
                g.FillRectangle(new SolidBrush(SettingsAndModes.EditPointColor), begin.Value.X - 2, begin.Value.Y - 2, 5, 5);
                g.FillRectangle(new SolidBrush(SettingsAndModes.EditPointColor), end.Value.X - 2, end.Value.Y - 2, 5, 5);
                g.DrawLine(new Pen(SettingsAndModes.EditLineColor, 1), begin.Value.ConvertToPoint(), end.Value.ConvertToPoint());
                DrawCenter(g);
            }

            public override void DrawSelectArea(Graphics g)
            {
                MyPoint? begin = Vector.FindPbyID(PointsIDs[0]);
                MyPoint? end = Vector.FindPbyID(PointsIDs[1]);
                g.FillRectangle(new SolidBrush(Color.White), begin.Value.X - 2, begin.Value.Y - 2, 5, 5);
                g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), begin.Value.X - 2, begin.Value.Y - 2, 5, 5);
                g.FillRectangle(new SolidBrush(Color.White), end.Value.X - 2, end.Value.Y - 2, 5, 5);
                g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), end.Value.X - 2, end.Value.Y - 2, 5, 5);
            }

            private void DrawCenter(Graphics g) //Прорисовываем центр
            {
                MyPoint? center = Vector.FindPbyID(PointsIDs[2]); //центр линии
                if (center == null) return; //если нет точки, не рисуем
                g.FillRectangle(new SolidBrush(SettingsAndModes.CenterPointColor), center.Value.X - 2, center.Value.Y - 2, 5, 5);
            }

            public override void RecalculateCenter() //Пересчет центра
            {
                MyPoint? begin = Vector.FindPbyID(PointsIDs[0]);
                MyPoint? end = Vector.FindPbyID(PointsIDs[1]); //последняя точка
                MyPoint? center = Vector.FindPbyID(PointsIDs[2]); //центр линии
                if (begin == null || end == null || center == null) return;
                Vector.SetCoordsP((begin.Value.X + end.Value.X) / 2, (begin.Value.Y + end.Value.Y) / 2, center);
            }

            public override GraphObject Clone(int dx, int dy) //Клонирование данного объекта, передается смещение по x и y
            {
                Point[] points = new Point[PointsIDs.Length];
                for (int i = 0; i < PointsIDs.Length; i++)
                {
                    MyPoint? curpoint = Vector.FindPbyID(PointsIDs[i]); //Ищем текущую точку
                    if (curpoint == null) return null;
                    Point p = new Point(curpoint.Value.X + dx, curpoint.Value.Y + dy); //Вычисляем новую позицию точки;
                    points[i] = p;
                }
                return new Line(thickness, thicknessColor, points);
            }
        }
        class VRectangle : Figure
        {
            public VRectangle(float thickness, Color thicknessColor, Color Сolor, Point[] Points)
            {
                this.thickness = thickness;
                this.thicknessColor = thicknessColor;
                this.color = Сolor;
                PointsIDs = new int[5]; //У прямоугольника(квадрата) будет храниться 4 точки + центр
                for (int i = 0; i < PointsIDs.Length; i++) //Перебираем список точек
                {
                    MyPoint mypoint = new MyPoint(Points[i].X, Points[i].Y, Vector.IDS++, this);
                    Vector.AddP(mypoint); //Добавляем точку в общий список
                    PointsIDs[i] = mypoint.ID;
                }
            }
            public override void Draw(Graphics g) //Отрисовывание прямоугольника
            {
                Point min = new Point(Int32.MaxValue, Int32.MaxValue), max = new Point();
                for (int i = 0; i < PointsIDs.Length - 1; i++)
                { // Берем длину на 1 меньше, т.к. последняя точка это центр
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    if (p.Value.X < min.X) min.X = p.Value.X;
                    if (p.Value.Y < min.Y) min.Y = p.Value.Y;
                    if (p.Value.X > max.X) max.X = p.Value.X; //Если у данной точки X больше, назначаем в переменную
                    if (p.Value.Y > max.Y) max.Y = p.Value.Y;
                }
                if (!color.IsEmpty) //Если у нас есть цвет заливки
                {
                    g.FillRectangle(new SolidBrush(color), min.X, min.Y, max.X - min.X, max.Y - min.Y);
                }
                if (!thicknessColor.IsEmpty) //Если у нас есть цвет контура
                {
                    g.DrawRectangle(new Pen(thicknessColor, thickness), min.X, min.Y, max.X - min.X, max.Y - min.Y);
                }
            }

            public override void Select(Graphics g) //Выбор прямоугольника
            {
                Point min = new Point(Int32.MaxValue, Int32.MaxValue), max = new Point();
                for (int i = 0; i < PointsIDs.Length - 1; i++)
                { // Берем длину на 1 меньше, т.к. последняя точка это центр
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    g.FillRectangle(new SolidBrush(SettingsAndModes.EditPointColor), p.Value.X - 2, p.Value.Y - 2, 5, 5);
                    //Ищем максимальную позицию и минимальную
                    if (p.Value.X < min.X) min.X = p.Value.X;
                    if (p.Value.Y < min.Y) min.Y = p.Value.Y;
                    if (p.Value.X > max.X) max.X = p.Value.X; //Если у данной точки X больше, назначаем в переменную
                    if (p.Value.Y > max.Y) max.Y = p.Value.Y;
                }
                g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), min.X, min.Y, max.X - min.X, max.Y - min.Y);
                DrawCenter(g);
            }

            public override void DrawSelectArea(Graphics g)
            {
                for (int i = 0; i < PointsIDs.Length - 1; i++)
                { // Берем длину на 1 меньше, т.к. последняя точка это центр
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    g.FillRectangle(new SolidBrush(Color.White), p.Value.X - 2, p.Value.Y - 2, 5, 5);
                    g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), p.Value.X - 2, p.Value.Y - 2, 5, 5);
                }
            }

            private void DrawCenter(Graphics g) //Прорисовываем центр
            {
                MyPoint? center = Vector.FindPbyID(PointsIDs[PointsIDs.Length - 1]); //центр прямоугольника
                if (center == null) return; //если нет точки, не рисуем
                                            //Показываем центр прямоугольника
                g.FillRectangle(new SolidBrush(SettingsAndModes.CenterPointColor), center.Value.X - 2, center.Value.Y - 2, 5, 5);
            }

            public override void RecalculateCenter() //Пересчет центра
            {
                MyPoint? begin = Vector.FindPbyID(PointsIDs[0]);
                MyPoint? end = Vector.FindPbyID(PointsIDs[1]); //последняя точка прямоугольника
                MyPoint? center = Vector.FindPbyID(PointsIDs[PointsIDs.Length - 1]); //центр
                if (begin == null || end == null || center == null) return;
                Vector.SetCoordsP((begin.Value.X + end.Value.X) / 2, (begin.Value.Y + end.Value.Y) / 2, center);
            }

            public override GraphObject Clone(int dx, int dy) //Клонирование данного объекта, передается смещение по x и y
            {
                Point[] points = new Point[PointsIDs.Length];
                for (int i = 0; i < PointsIDs.Length; i++)
                {
                    MyPoint? curpoint = Vector.FindPbyID(PointsIDs[i]); //Ищем текущую точку
                    if (curpoint == null) return null;
                    Point p = new Point(curpoint.Value.X + dx, curpoint.Value.Y + dy); //Вычисляем новую позицию точки
                    points[i] = p;
                }
                return new VRectangle(thickness, thicknessColor, color, points);
            }
        }
        class VEllipse : Figure
        {
            public VEllipse(float thickness, Color thicknessColor, Color Сolor, Point[] Points)
            {
                this.thickness = thickness; //Толщина линии
                this.thicknessColor = thicknessColor;
                this.color = Сolor;
                PointsIDs = new int[9]; //У эллипса будет храниться 4 точки + 4 точки выделения + центр
                for (int i = 0; i < PointsIDs.Length - 4; i++) //Перебираем список точек, -4 т.к. мы точки эллипса будем высчитывать сами
                {
                    MyPoint mypoint = new MyPoint(Points[i].X, Points[i].Y, Vector.IDS++, this);
                    Vector.AddP(mypoint); //Добавляем точку в общий список
                    PointsIDs[i + 4] = mypoint.ID;
                }
                //Верхние точки прямоугольника выделителя
                MyPoint point = new MyPoint((Points[0].X + Points[3].X) / 2, (Points[0].Y + Points[3].Y) / 2, Vector.IDS++, this);
                Vector.AddP(point); //Добавляем точку в общий список
                PointsIDs[0] = point.ID;
                point = new MyPoint((Points[3].X + Points[1].X) / 2, (Points[3].Y + Points[1].Y) / 2, Vector.IDS++, this);
                Vector.AddP(point); //Добавляем точку в общий список
                PointsIDs[1] = point.ID;
                point = new MyPoint((Points[1].X + Points[2].X) / 2, (Points[1].Y + Points[2].Y) / 2, Vector.IDS++, this);
                Vector.AddP(point); //Добавляем точку в общий список
                PointsIDs[2] = point.ID;
                point = new MyPoint((Points[2].X + Points[0].X) / 2, (Points[2].Y + Points[0].Y) / 2, Vector.IDS++, this);
                Vector.AddP(point);
                PointsIDs[3] = point.ID;
            }
            public override void Draw(Graphics g) //Отрисовывание эллипса
            {
                Point min = new Point(Int32.MaxValue, Int32.MaxValue), max = new Point();
                for (int i = 4; i < PointsIDs.Length - 1; i++)
                { // Берем длину на 1 меньше, т.к. последняя точка это центр и начинаем с 5 элемента, т.к. нас интересует отрисовка эллипса
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    if (p.Value.X < min.X) min.X = p.Value.X;
                    if (p.Value.Y < min.Y) min.Y = p.Value.Y;
                    if (p.Value.X > max.X) max.X = p.Value.X; //Если у данной точки X больше, назначаем в переменную
                    if (p.Value.Y > max.Y) max.Y = p.Value.Y;
                }
                if (!color.IsEmpty) //Если у нас есть цвет заливки
                {
                    g.FillEllipse(new SolidBrush(color), min.X, min.Y, max.X - min.X, max.Y - min.Y);

                }
                if (!thicknessColor.IsEmpty) //Если у нас есть цвет контура
                {
                    g.DrawEllipse(new Pen(thicknessColor, thickness), min.X, min.Y, max.X - min.X, max.Y - min.Y);
                }
            }

            public override void Select(Graphics g) //Выбор эллипса
            {
                Point min = new Point(Int32.MaxValue, Int32.MaxValue), max = new Point();
                for (int i = 0; i < PointsIDs.Length - 5; i++)
                { // Берем длину на 5 меньше, т.к. мы отрисовываем точки эллипса
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    g.FillRectangle(new SolidBrush(SettingsAndModes.EditPointColor), p.Value.X - 2, p.Value.Y - 2, 5, 5);
                }
                //Выделяем сам эллипс
                for (int i = 4; i < PointsIDs.Length - 1; i++)
                {
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    if (p.Value.X < min.X) min.X = p.Value.X;
                    if (p.Value.Y < min.Y) min.Y = p.Value.Y;
                    if (p.Value.X > max.X) max.X = p.Value.X; //Если у данной точки X больше, назначаем в переменную
                    if (p.Value.Y > max.Y) max.Y = p.Value.Y;
                }
                g.DrawEllipse(new Pen(SettingsAndModes.EditLineColor, 1), min.X, min.Y, max.X - min.X, max.Y - min.Y);
                DrawCenter(g);
            }

            public override void DrawSelectArea(Graphics g)
            {
                Point min = new Point(Int32.MaxValue, Int32.MaxValue), max = new Point();
                for (int i = 4; i < PointsIDs.Length - 1; i++)
                { // Берем длину на 1 меньше, т.к. последняя точка это центр и начинаем с 5 элемента, т.к. нас интересует отрисовка прямоугольника-выделителя
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    if (p.Value.X < min.X) min.X = p.Value.X;
                    if (p.Value.Y < min.Y) min.Y = p.Value.Y;
                    if (p.Value.X > max.X) max.X = p.Value.X; //Если у данной точки X больше, назначаем в переменную
                    if (p.Value.Y > max.Y) max.Y = p.Value.Y;
                }
                g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), min.X, min.Y, max.X - min.X, max.Y - min.Y);
                for (int i = 4; i < PointsIDs.Length - 1; i++)
                { // Берем длину на 1 меньше, т.к. последняя точка это центр и начинаем с 5 элемента, т.к. нас интересует отрисовка квадратиков-точек у прямоугольника-выделителя
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    g.FillRectangle(new SolidBrush(Color.White), p.Value.X - 2, p.Value.Y - 2, 5, 5);
                    g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), p.Value.X - 2, p.Value.Y - 2, 5, 5);
                }
            }

            private void DrawCenter(Graphics g) //Прорисовываем центр
            {
                MyPoint? center = Vector.FindPbyID(PointsIDs[PointsIDs.Length - 1]); //центр эллипса
                if (center == null) return; //если нет точки, не рисуем
                                            //Показываем центр эллипса
                g.FillRectangle(new SolidBrush(SettingsAndModes.CenterPointColor), center.Value.X - 2, center.Value.Y - 2, 5, 5);
            }

            public override void RecalculateCenter() //Пересчет центра
            {
                MyPoint? begin = Vector.FindPbyID(PointsIDs[4]);
                MyPoint? end = Vector.FindPbyID(PointsIDs[5]); //последняя точка прямоугольника-выделителя
                MyPoint? center = Vector.FindPbyID(PointsIDs[PointsIDs.Length - 1]); //центр
                if (begin == null || end == null || center == null) return;
                Vector.SetCoordsP((begin.Value.X + end.Value.X) / 2, (begin.Value.Y + end.Value.Y) / 2, center);
            }

            public void RecalculatePoints()
            {
                Point min = new Point(Int32.MaxValue, Int32.MaxValue), max = new Point();
                for (int i = 4; i < PointsIDs.Length - 1; i++)
                { // Берем длину на 1 меньше, т.к. последняя точка это центр и начинаем с 5 элемента, т.к. нас интересует вычисление точек эллипса заново по точкам прямоугольника-выделителя
                    MyPoint? p = Vector.FindPbyID(PointsIDs[i]);
                    if (p == null) return;
                    if (p.Value.X < min.X) min.X = p.Value.X;
                    if (p.Value.Y < min.Y) min.Y = p.Value.Y;
                    if (p.Value.X > max.X) max.X = p.Value.X; //Если у данной точки X больше, назначаем в переменную
                    if (p.Value.Y > max.Y) max.Y = p.Value.Y;
                }
                //Вычисляем точки самого эллипса
                Vector.SetCoordsP((min.X + max.X) / 2, min.Y, Vector.FindPbyID(GetPointsIDs()[0]));
                //Правые точки прямоугольника выделителя
                Vector.SetCoordsP(max.X, (min.Y + max.Y) / 2, Vector.FindPbyID(GetPointsIDs()[1]));
                //Нижние точки прямоугольника выделителя
                Vector.SetCoordsP((max.X + min.X) / 2, max.Y, Vector.FindPbyID(GetPointsIDs()[2]));
                //Левые точки прямоугольника выделителя
                Vector.SetCoordsP(min.X, (max.Y + min.Y) / 2, Vector.FindPbyID(GetPointsIDs()[3]));
            }

            public override GraphObject Clone(int dx, int dy) //Клонирование данного объекта, передается смещение по x и y
            {
                Point[] points = new Point[PointsIDs.Length];
                for (int i = 0; i < PointsIDs.Length; i++)
                {
                    MyPoint? curpoint = Vector.FindPbyID(PointsIDs[i]); //Ищем текущую точку
                    if (curpoint == null) return null;
                    Point p = new Point(curpoint.Value.X + dx, curpoint.Value.Y + dy); //Вычисляем новую позицию точки
                    points[i] = p;
                }
                return new VEllipse(thickness, thicknessColor, color, points);
            }
        }
        public Form1()
        {
            InitializeComponent();
        }

        private void pictureBox1_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button.Equals(MouseButtons.Left))
            {
                switch (SettingsAndModes.Mode)
                {
                    case SettingsAndModes.EditorMode.Cursor:
                        {
                            double minR = SettingsAndModes.Eps; //Константа
                            foreach (Point point in SelectAreaPoints) //Перебираем точки выделения если они есть
                            {
                                if (Math.Sqrt((e.X - point.X) * (e.X - point.X) + (e.Y - point.Y) * (e.Y - point.Y)) < minR) //Сравниваем, близко ли мы нажали к точке
                                {
                                    SelectedAreaPoint = point; //Назначаем точку
                                    minR = Math.Sqrt((e.X - point.X) * (e.X - point.X) + (e.Y - point.Y) * (e.Y - point.Y)); //Пересчитываем минимальное расстояние
                                }
                            }
                            if (SelectedAreaPoint != null)
                            {
                                RelativelyCoords.Clear(); //Очищаем список
                                Point p0 = SelectAreaPoints[0]; //Минимальный угол прямоугольника-выделителя
                                Point p1 = SelectAreaPoints[1];
                                float width = p1.X - p0.X, height = p1.Y - p0.Y;
                                foreach (GraphObject vobject in SelectedFigures)
                                {
                                    if (vobject is Line)
                                    {
                                        for (int k = 0; k < vobject.GetPointsIDs().Length - 1; k++)
                                        {
                                            MyPoint? p = Vector.FindPbyID(vobject.GetPointsIDs()[k]); //Точка линии
                                            if (p == null) return;
                                            RelativelyCoords.Add(new PointF((p.Value.X - p0.X) / width, (p.Value.Y - p0.Y) / height));
                                        }
                                    }
                                    else if (vobject is VRectangle)
                                    {
                                        for (int k = 0; k < vobject.GetPointsIDs().Length - 1; k++)
                                        {
                                            MyPoint? p = Vector.FindPbyID(vobject.GetPointsIDs()[k]); //Точка прямоугольника
                                            if (p == null) return;
                                            RelativelyCoords.Add(new PointF((p.Value.X - p0.X) / width, (p.Value.Y - p0.Y) / height));
                                        }
                                    }
                                    else if (vobject is VEllipse)
                                    {
                                        for (int k = 4; k < vobject.GetPointsIDs().Length - 1; k++)
                                        { // Берем длину на 1 меньше, т.к. мы работаем с точками выделителями эллипса
                                            MyPoint? p = Vector.FindPbyID(vobject.GetPointsIDs()[k]); //Точка выделителя эллипса
                                            if (p == null) return;
                                            RelativelyCoords.Add(new PointF((p.Value.X - p0.X) / width, (p.Value.Y - p0.Y) / height));
                                        }
                                    }
                                }
                                SettingsAndModes.CMode = SettingsAndModes.CursorMode.Transform;
                            }
                            else
                            {
                                MyPoint? min = null; //По умолчанию точка не найдена
                                minR = SettingsAndModes.Eps; //Константа
                                foreach (MyPoint point in Vector.VPoints) //Перебираем все точки
                                {
                                    if (Math.Sqrt((e.X - point.X) * (e.X - point.X) + (e.Y - point.Y) * (e.Y - point.Y)) < minR) //Сравниваем, близко ли мы нажали к точке
                                    {
                                        min = point; //Назначаем точку
                                        minR = Math.Sqrt((e.X - point.X) * (e.X - point.X) + (e.Y - point.Y) * (e.Y - point.Y)); //Пересчитываем минимальное расстояние
                                    }
                                }
                                if (min != null)
                                {
                                    SelectPoint = min.Value;
                                    GraphObject vobject = SelectPoint.Value.VObject; //Берем фигуру, которой принадлежит точка

                                    if (!SelectedFigures.Contains(vobject)) //Если фигура еще не была выбрана
                                    {
                                        if (vobject is VEllipse) //Если фигура, которой принадлежит точка эллипс, нужно проверить чтоб нажатая точка не была точкой выделения
                                        {
                                            for (int i = 4; i < 8; i++)
                                            {
                                                //Мы в кастомных фигурах записывали, сколько у них точек. Поэтому, вычитаем 1 и прибавляем i, т.к. точки выделения записываются после точек фигуры, а центр в конце
                                                if (vobject.GetPointsIDs()[i] == SelectPoint.Value.ID)
                                                {
                                                    continue;
                                                }
                                            }
                                        }
                                        SelectedFigures.Clear(); //Очищаем выбранные фигуры/объекты
                                        SelectedFigures.Add(vobject); //Мы выделили фигуру, нажав на ее точку
                                        SettingsAndModes.CMode = SettingsAndModes.CursorMode.Select; //Назначаем обычный режим на курсор
                                        pictureBox1.Invalidate();
                                        thicknessBar.Value = (int)(vobject.Thickness * 100);

                                        fill = SelectedFigures[0] is Figure ? ((Figure)SelectedFigures[0]).Color : Color.Empty;  //Записываем цвет заливки, если это не Figure, то цвет заливки будет пустой 
                                        thickness = SelectedFigures[0].ThicknessColor; //Записываем цвет обводки
                                    }
                                    else
                                    {
                                        if (vobject is Line) //Линия
                                        {
                                            for (int i = 0; i < vobject.GetPointsIDs().Length; i++)
                                            {
                                                if (vobject.GetPointsIDs()[i] == SelectPoint.Value.ID)
                                                {
                                                    switch (i)
                                                    {
                                                        case 0:
                                                        case 1: //Точки линии, их можно двигать
                                                            {
                                                                if (SelectedFigures.Count > 1) //Мы не можем редактировать точки одной фигуры когда выбрано несколько, мы можем только двигать
                                                                {
                                                                    SettingsAndModes.CMode = SettingsAndModes.CursorMode.MoveFigure;
                                                                }
                                                                else
                                                                {
                                                                    SettingsAndModes.CMode = SettingsAndModes.CursorMode.MovePoint;
                                                                }

                                                                break;
                                                            }
                                                        case 2: //Центр линии, можем двигать линию
                                                            {
                                                                SettingsAndModes.CMode = SettingsAndModes.CursorMode.MoveFigure;
                                                                break;
                                                            }
                                                    }
                                                    break;
                                                }
                                            }
                                        }
                                        else if (vobject is VRectangle) //Прямоугольник
                                        {
                                            for (int i = 0; i < vobject.GetPointsIDs().Length; i++)
                                            {
                                                if (vobject.GetPointsIDs()[i] == SelectPoint.Value.ID)
                                                {
                                                    switch (i)
                                                    {
                                                        case 0:
                                                        case 1:
                                                        case 2:
                                                        case 3:
                                                            {
                                                                if (SelectedFigures.Count > 1) //Мы не можем масштабировать прямоугольник когда выбрано несколько фигур, мы можем только двигать
                                                                {
                                                                    SettingsAndModes.CMode = SettingsAndModes.CursorMode.MoveFigure;
                                                                }
                                                                else
                                                                {
                                                                    SettingsAndModes.CMode = SettingsAndModes.CursorMode.Transform;
                                                                }

                                                                break;
                                                            }
                                                        case 4: //Центр прямоугольника, можно двигать прямоугольник

                                                            {
                                                                SettingsAndModes.CMode = SettingsAndModes.CursorMode.MoveFigure;
                                                                break;

                                                            }
                                                    }
                                                    break;
                                                }
                                            }
                                        }
                                        else if (vobject is VEllipse) //Эллипс
                                        {
                                            for (int i = 0; i < vobject.GetPointsIDs().Length; i++)
                                            {
                                                if (vobject.GetPointsIDs()[i] == SelectPoint.Value.ID)
                                                {
                                                    switch (i)
                                                    {
                                                        case 0:
                                                        case 1:
                                                        case 2:
                                                        case 3: //Точки эллипса, можно двигать эллипс
                                                        case 8: //Центр эллипса, можно двигать
                                                            {
                                                                SettingsAndModes.CMode = SettingsAndModes.CursorMode.MoveFigure;
                                                                break;
                                                            }
                                                        case 4:
                                                        case 5:
                                                        case 6:
                                                        case 7:
                                                            {
                                                                if (SelectedFigures.Count == 1)
                                                                {
                                                                    SettingsAndModes.CMode = SettingsAndModes.CursorMode.Transform;
                                                                }
                                                                break;
                                                            }
                                                    }
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                    pictureBox1.ContextMenuStrip = CopyDeleteMenu;
                                }
                                else
                                {
                                    SelectedFigures.Clear(); //Очищаем выбранные фигуры/объекты
                                    SelectPoint = null;
                                    SelectedAreaPoint = null;
                                    SettingsAndModes.CMode = SettingsAndModes.CursorMode.Select; //Назначаем обычный режим на курсор
                                    MousePrevPoint = new Point(e.X, e.Y); //Сохраняем точку, в которой мы сделали клик
                                    pictureBox1.ContextMenuStrip = PasteMenu; //Назначаем меню вставки
                                    pictureBox1.Invalidate();
                                    thicknessBar.Value = 100;
                                }
                            }

                            break;
                        }
                    case SettingsAndModes.EditorMode.Line:
                    case SettingsAndModes.EditorMode.Circle:
                    case SettingsAndModes.EditorMode.Rectangle:
                        {
                            SelectedFigures.Clear(); //Очищаем выбранные фигуры/объекты
                            MousePrevPoint = new Point(e.X, e.Y); //Сохраняем точку, в которой мы сделали клик
                            pictureBox1.Invalidate();
                            break;
                        }
                }
                IsLeftMousePressed = true; //Мы зажали левую клавишу мышки
            }
        }

        private void pictureBox1_MouseMove(object sender, MouseEventArgs e)
        {
            switch (SettingsAndModes.Mode)
            {
                case SettingsAndModes.EditorMode.Cursor:
                    {
                        if (IsLeftMousePressed)
                        {
                            if (SelectPoint.HasValue)
                            {
                                GraphObject vobject = SelectPoint.Value.VObject; //Берем фигуру, которой принадлежит точка
                                switch (SettingsAndModes.CMode)
                                {
                                    case SettingsAndModes.CursorMode.MovePoint: 
                                        {
                                            if (!(vobject is Line)) //Движение точки доступно только линии
                                            {
                                                SettingsAndModes.CMode = SettingsAndModes.CursorMode.Select;
                                                return;
                                            }
                                            int dx = e.X - SelectPoint.Value.X, dy = e.Y - SelectPoint.Value.Y;
                                            Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                            MyPoint newp = SelectPoint.Value;
                                            newp.X = SelectPoint.Value.X + dx;
                                            newp.Y = SelectPoint.Value.Y + dy;
                                            SelectPoint = newp;
                                            vobject.RecalculateCenter();
                                            break;
                                        }
                                    case SettingsAndModes.CursorMode.MoveFigure: //Если установлен режим движения фигуры
                                        {
                                            int dx = e.X - SelectPoint.Value.X, dy = e.Y - SelectPoint.Value.Y;
                                            if (SelectedFigures.Count > 1)
                                            {
                                                Point min = new Point(Int32.MaxValue, Int32.MaxValue);
                                                Point max = new Point();
                                                foreach (GraphObject curobj in SelectedFigures)
                                                {
                                                    foreach (int ID in curobj.GetPointsIDs()) //Перебираем их точки
                                                    {
                                                        MyPoint? p = Vector.FindPbyID(ID);
                                                        if (p == null) return;
                                                        if (p.Value.X < min.X) min.X = p.Value.X;
                                                        if (p.Value.Y < min.Y) min.Y = p.Value.Y;
                                                        if (p.Value.X > max.X) max.X = p.Value.X; //Если у данной точки X больше, назначаем в переменную
                                                        if (p.Value.Y > max.Y) max.Y = p.Value.Y;
                                                        Vector.SetCoordsP(p.Value.X + dx, p.Value.Y + dy, p);
                                                    }
                                                }
                                                SelectAreaPoints = new Point[] { min, max, new Point(min.X, max.Y), new Point(max.X, min.Y) };
                                            }
                                            else
                                            {
                                                foreach (int ID in vobject.GetPointsIDs())
                                                {
                                                    MyPoint? p = Vector.FindPbyID(ID);
                                                    if (p == null) continue;
                                                    Vector.SetCoordsP(p.Value.X + dx, p.Value.Y + dy, p);
                                                }
                                            }
                                            MyPoint newp = SelectPoint.Value;
                                            newp.X = SelectPoint.Value.X + dx;
                                            newp.Y = SelectPoint.Value.Y + dy;
                                            SelectPoint = newp;
                                            break;
                                        }
                                    case SettingsAndModes.CursorMode.Transform:
                                        {
                                            int dx = e.X - SelectPoint.Value.X, dy = e.Y - SelectPoint.Value.Y;
                                            if (vobject is VRectangle)
                                            {
                                                for (int i = 0; i < vobject.GetPointsIDs().Length - 1; i++)
                                                {
                                                    if (vobject.GetPointsIDs()[i] == SelectPoint.Value.ID)
                                                    {
                                                        switch (i)
                                                        {
                                                            case 0:
                                                                {
                                                                    MyPoint? p2 = Vector.FindPbyID(vobject.GetPointsIDs()[2]);
                                                                    MyPoint? p3 = Vector.FindPbyID(vobject.GetPointsIDs()[3]);
                                                                    if (p2 == null || p3 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p2.Value.X + dx, p2.Value.Y, p2);
                                                                    Vector.SetCoordsP(p3.Value.X, p3.Value.Y + dy, p3);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    break;
                                                                }
                                                            case 1:
                                                                {
                                                                    MyPoint? p2 = Vector.FindPbyID(vobject.GetPointsIDs()[2]);
                                                                    MyPoint? p3 = Vector.FindPbyID(vobject.GetPointsIDs()[3]);
                                                                    if (p2 == null || p3 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p2.Value.X, p2.Value.Y + dy, p2);
                                                                    Vector.SetCoordsP(p3.Value.X + dx, p3.Value.Y, p3);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    break;
                                                                }
                                                            case 2:
                                                                {
                                                                    MyPoint? p0 = Vector.FindPbyID(vobject.GetPointsIDs()[0]);
                                                                    MyPoint? p1 = Vector.FindPbyID(vobject.GetPointsIDs()[1]);
                                                                    if (p0 == null || p1 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p0.Value.X + dx, p0.Value.Y, p0);
                                                                    Vector.SetCoordsP(p1.Value.X, p1.Value.Y + dy, p1);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    break;
                                                                }
                                                            case 3:
                                                                {
                                                                    MyPoint? p0 = Vector.FindPbyID(vobject.GetPointsIDs()[0]);
                                                                    MyPoint? p1 = Vector.FindPbyID(vobject.GetPointsIDs()[1]);
                                                                    if (p0 == null || p1 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p0.Value.X, p0.Value.Y + dy, p0);
                                                                    Vector.SetCoordsP(p1.Value.X + dx, p1.Value.Y, p1);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    break;
                                                                }
                                                        }
                                                        break;
                                                    }

                                                }
                                            }
                                            else if (vobject is VEllipse)
                                            {
                                                for (int i = 4; i < vobject.GetPointsIDs().Length - 1; i++)
                                                {
                                                    if (vobject.GetPointsIDs()[i] == SelectPoint.Value.ID)
                                                    {
                                                        switch (i)
                                                        {
                                                            case 4:
                                                                {
                                                                    MyPoint? p6 = Vector.FindPbyID(vobject.GetPointsIDs()[6]);
                                                                    MyPoint? p7 = Vector.FindPbyID(vobject.GetPointsIDs()[7]);
                                                                    if (p6 == null || p7 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p6.Value.X + dx, p6.Value.Y, p6);
                                                                    Vector.SetCoordsP(p7.Value.X, p7.Value.Y + dy, p7);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    ((VEllipse)vobject).RecalculatePoints();
                                                                    break;
                                                                }
                                                            case 5:
                                                                {
                                                                    MyPoint? p6 = Vector.FindPbyID(vobject.GetPointsIDs()[6]);
                                                                    MyPoint? p7 = Vector.FindPbyID(vobject.GetPointsIDs()[7]);
                                                                    if (p6 == null || p7 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p6.Value.X, p6.Value.Y + dy, p6);
                                                                    Vector.SetCoordsP(p7.Value.X + dx, p7.Value.Y, p7);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    ((VEllipse)vobject).RecalculatePoints();
                                                                    break;
                                                                }
                                                            case 6:
                                                                {
                                                                    MyPoint? p4 = Vector.FindPbyID(vobject.GetPointsIDs()[4]);
                                                                    MyPoint? p5 = Vector.FindPbyID(vobject.GetPointsIDs()[5]);
                                                                    if (p4 == null || p5 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p4.Value.X + dx, p4.Value.Y, p4);
                                                                    Vector.SetCoordsP(p5.Value.X, p5.Value.Y + dy, p5);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    ((VEllipse)vobject).RecalculatePoints();
                                                                    break;
                                                                }
                                                            case 7:
                                                                {
                                                                    MyPoint? p4 = Vector.FindPbyID(vobject.GetPointsIDs()[4]);
                                                                    MyPoint? p5 = Vector.FindPbyID(vobject.GetPointsIDs()[5]);
                                                                    if (p4 == null || p5 == null) return;
                                                                    Vector.SetCoordsP(SelectPoint.Value.X + dx, SelectPoint.Value.Y + dy, SelectPoint);
                                                                    Vector.SetCoordsP(p4.Value.X, p4.Value.Y + dy, p4);
                                                                    Vector.SetCoordsP(p5.Value.X + dx, p5.Value.Y, p5);
                                                                    MyPoint newp = SelectPoint.Value;
                                                                    newp.X = SelectPoint.Value.X + dx;
                                                                    newp.Y = SelectPoint.Value.Y + dy;
                                                                    SelectPoint = newp;
                                                                    vobject.RecalculateCenter();
                                                                    ((VEllipse)vobject).RecalculatePoints();
                                                                    break;
                                                                }
                                                        }
                                                        break;
                                                    }

                                                }
                                            }
                                            break;
                                        }
                                }
                            }
                            else if (SelectedAreaPoint.HasValue && SettingsAndModes.CMode == SettingsAndModes.CursorMode.Transform)
                            { //Если мы нажали на точку масштабирования у прямоугольника-выделителя
                                int dx = e.X - SelectedAreaPoint.Value.X, dy = e.Y - SelectedAreaPoint.Value.Y;
                                for (int i = 0; i < SelectAreaPoints.Length; i++)
                                {
                                    if (SelectAreaPoints[i] == SelectedAreaPoint)
                                    {
                                        switch (i)
                                        {
                                            case 0:
                                                {
                                                    Point p2 = SelectAreaPoints[2];
                                                    Point p3 = SelectAreaPoints[3];
                                                    SelectAreaPoints[i] = new Point(SelectedAreaPoint.Value.X + dx, SelectedAreaPoint.Value.Y + dy);
                                                    SelectedAreaPoint = SelectAreaPoints[i];
                                                    p2.X += dx;
                                                    SelectAreaPoints[2] = p2;
                                                    p3.Y += dy;
                                                    SelectAreaPoints[3] = p3;
                                                    break;
                                                }
                                            case 1:
                                                {
                                                    Point p2 = SelectAreaPoints[2];
                                                    Point p3 = SelectAreaPoints[3];
                                                    SelectAreaPoints[i] = new Point(SelectedAreaPoint.Value.X + dx, SelectedAreaPoint.Value.Y + dy);
                                                    SelectedAreaPoint = SelectAreaPoints[i];
                                                    p2.Y += dy;
                                                    SelectAreaPoints[2] = p2;
                                                    p3.X += dx;
                                                    SelectAreaPoints[3] = p3;
                                                    break;
                                                }
                                            case 2:
                                                {
                                                    Point p0 = SelectAreaPoints[0];
                                                    Point p1 = SelectAreaPoints[1];
                                                    SelectAreaPoints[i] = new Point(SelectedAreaPoint.Value.X + dx, SelectedAreaPoint.Value.Y + dy);
                                                    SelectedAreaPoint = SelectAreaPoints[i];
                                                    p0.X += dx;
                                                    SelectAreaPoints[0] = p0;
                                                    p1.Y += dy;
                                                    SelectAreaPoints[1] = p1;
                                                    break;
                                                }
                                            case 3:
                                                {
                                                    Point p0 = SelectAreaPoints[0];
                                                    Point p1 = SelectAreaPoints[1];
                                                    SelectAreaPoints[i] = new Point(SelectedAreaPoint.Value.X + dx, SelectedAreaPoint.Value.Y + dy);
                                                    SelectedAreaPoint = SelectAreaPoints[i];
                                                    p0.Y += dy;
                                                    SelectAreaPoints[0] = p0;
                                                    p1.X += dx;
                                                    SelectAreaPoints[1] = p1;
                                                    break;
                                                }
                                        }
                                        Point min = SelectAreaPoints[0];
                                        Point max = SelectAreaPoints[1];
                                        float width = max.X - min.X, height = max.Y - min.Y;
                                        int j = 0;
                                        foreach (GraphObject vobject in SelectedFigures)
                                        {
                                            if (vobject is Line)
                                            {
                                                for (int k = 0; k < vobject.GetPointsIDs().Length - 1; k++)
                                                {
                                                    MyPoint? p = Vector.FindPbyID(vobject.GetPointsIDs()[k]); //Точка линии
                                                    if (p == null) return;
                                                    Vector.SetCoordsP((int)(min.X + RelativelyCoords[j].X * width), (int)(min.Y + RelativelyCoords[j].Y * height), p); //Назначаем точки координаты
                                                    j++;
                                                }

                                            }
                                            else if (vobject is VRectangle)
                                            {
                                                for (int k = 0; k < vobject.GetPointsIDs().Length - 1; k++)
                                                {
                                                    MyPoint? p = Vector.FindPbyID(vobject.GetPointsIDs()[k]); //Точка прямоугольника
                                                    if (p == null) return;
                                                    Vector.SetCoordsP((int)(min.X + RelativelyCoords[j].X * width), (int)(min.Y + RelativelyCoords[j].Y * height), p); //Назначаем точки координаты
                                                    j++;
                                                }
                                            }
                                            else if (vobject is VEllipse)
                                            {
                                                for (int k = 4; k < vobject.GetPointsIDs().Length - 1; k++)
                                                { // Берем длину на 1 меньше, т.к. мы работаем с точками эллипса
                                                    MyPoint? p = Vector.FindPbyID(vobject.GetPointsIDs()[k]); //Точка выделителя эллипса
                                                    if (p == null) return;
                                                    Vector.SetCoordsP((int)(min.X + RelativelyCoords[j].X * width), (int)(min.Y + RelativelyCoords[j].Y * height), p); //Назначаем точки координаты
                                                    j++;
                                                }
                                                ((VEllipse)vobject).RecalculatePoints();
                                            }
                                            vobject.RecalculateCenter();
                                        }
                                        break;
                                    }
                                }
                            }
                        }
                        pictureBox1.Invalidate();
                        break;
                    }
                case SettingsAndModes.EditorMode.Line:
                case SettingsAndModes.EditorMode.Circle:
                case SettingsAndModes.EditorMode.Rectangle:
                    {
                        if (IsLeftMousePressed)
                        {
                            pictureBox1.Invalidate();
                        }
                        break;
                    }
            }
            MouseCurrentPoint = new Point(e.X, e.Y);
        }

        private void pictureBox1_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button.Equals(MouseButtons.Left))
            {
                switch (SettingsAndModes.Mode)
                {
                    case SettingsAndModes.EditorMode.Cursor:
                        {
                            if (IsLeftMousePressed)
                            {
                                MouseCurrentPoint = new Point(e.X, e.Y);
                                switch (SettingsAndModes.CMode)
                                {
                                    case SettingsAndModes.CursorMode.Select:
                                        {
                                            if (SelectPoint == null && SelectedAreaPoint == null)
                                            {
                                                foreach (GraphObject vobject in Vector.GetAllFigures())
                                                {
                                                    int i = 0;
                                                    foreach (int ID in vobject.GetPointsIDs())
                                                    {
                                                        if (vobject is VEllipse) //Если фигура, которой принадлежит точка эллипс, нужно проверить чтоб нажатая точка не была точкой выделения
                                                        {
                                                            if (i != vobject.GetPointsIDs().Length - 1 && i >= 4) //Если точка не центр и не составляет фигуру, значит это точка выделения, пропускаем
                                                            {
                                                                i++;
                                                                continue;
                                                            }
                                                        }
                                                        MyPoint? point = Vector.FindPbyID(ID);
                                                        if (!point.HasValue) continue;
                                                        //Условие вхождения точки фигуры в область
                                                        if (point.Value.X <= Math.Max(MousePrevPoint.X, MouseCurrentPoint.X) &&
                                                            point.Value.X >= Math.Min(MousePrevPoint.X, MouseCurrentPoint.X) &&
                                                            point.Value.Y <= Math.Max(MousePrevPoint.Y, MouseCurrentPoint.Y) &&
                                                                 point.Value.Y >= Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y))
                                                        {
                                                            SelectedFigures.Add(vobject); //Выделяем объект
                                                            pictureBox1.ContextMenuStrip = CopyDeleteMenu;
                                                            break;
                                                        }
                                                        i++;
                                                    }
                                                }
                                                if (SelectedFigures.Count > 0)
                                                {
                                                    bool IsSameColor = true, IsSameThickColor = true, IsSameThick = true; //Сверяем, одинаковые ли цвета и толщина у фигур
                                                    Color fill = SelectedFigures[0] is Figure ? ((Figure)SelectedFigures[0]).Color : Color.Empty, thickColor = SelectedFigures[0].ThicknessColor; //Записываем цвет заливки и цвет обводки, если это не Figure, то цвет заливки будет пустой 
                                                    float thick = SelectedFigures[0].Thickness;
                                                    Point min = new Point(Int32.MaxValue, Int32.MaxValue);
                                                    Point max = new Point();
                                                    foreach (GraphObject vobject in SelectedFigures)
                                                    {
                                                        IsSameColor = fill == (vobject is Figure ? ((Figure)vobject).Color : Color.Empty); 
                                                        IsSameThick = thick == vobject.Thickness; //Толщина обводки
                                                        IsSameThickColor = thickColor == vobject.ThicknessColor; //Цвет обводки
                                                        foreach (int ID in vobject.GetPointsIDs())
                                                        {
                                                            MyPoint? point = Vector.FindPbyID(ID);
                                                            if (!point.HasValue) continue;
                                                            //Ищем максимальную позицию и минимальную
                                                            if (point.Value.X < min.X) min.X = point.Value.X;
                                                            if (point.Value.Y < min.Y) min.Y = point.Value.Y;
                                                            if (point.Value.X > max.X) max.X = point.Value.X; //Если у данной точки X больше, назначаем в переменную
                                                            if (point.Value.Y > max.Y) max.Y = point.Value.Y;
                                                        }
                                                    }
                                                    if (IsSameColor) this.fill = fill; //Если у всех фигур один и тот же цвет заливки, назначаем его в переменную текущего выбранного первого цвета
                                                    else this.fill = Color.Empty;
                                                    if (IsSameThickColor) this.thickness = thickColor;
                                                    else this.thickness = Color.Empty;
                                                    if (IsSameThick)
                                                    {
                                                        thicknessBar.Value = (int)(thick * 100);
                                                    }
                                                    else
                                                    {
                                                        thicknessBar.Value = 100; //Стандартная толщина
                                                    }
                                                    SelectAreaPoints = new Point[] { min, max, new Point(min.X, max.Y), new Point(max.X, min.Y) };
                                                }
                                            }
                                            break;
                                        }
                                }
                                SettingsAndModes.CMode = SettingsAndModes.CursorMode.Select; //Возвращаем стандартный мод назад
                                SelectedAreaPoint = null;
                                SelectPoint = null;
                                pictureBox1.Invalidate();
                            }
                            break;
                        }
                    case SettingsAndModes.EditorMode.Line:
                        {
                            if (IsLeftMousePressed)
                            {
                                MouseCurrentPoint = new Point(e.X, e.Y);
                                pictureBox1.Invalidate();
                                Line line = new Line(thicknessBar.Value / 100f, thickness, new Point[] { MousePrevPoint, MouseCurrentPoint, new Point(((MousePrevPoint.X + MouseCurrentPoint.X) / 2),
                                    ((MousePrevPoint.Y + MouseCurrentPoint.Y) / 2)) }); //Создаем экземпляр класса Line, передаем точки
                                Vector.AddNewFigure(line);
                                SelectedFigures.Add(line);
                                pictureBox1.ContextMenuStrip = CopyDeleteMenu;
                            }
                            break;
                        }
                    case SettingsAndModes.EditorMode.Circle:
                        {
                            if (IsLeftMousePressed)
                            {
                                MouseCurrentPoint = new Point(e.X, e.Y);
                                pictureBox1.Invalidate();
                                VEllipse ellipse = new VEllipse(thicknessBar.Value / 100f, thickness, fill, new Point[] { new Point(Math.Min(MousePrevPoint.X, MouseCurrentPoint.X), Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(Math.Max(MousePrevPoint.X, MouseCurrentPoint.X), Math.Max(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(Math.Min(MousePrevPoint.X, MouseCurrentPoint.X), Math.Max(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(Math.Max(MousePrevPoint.X, MouseCurrentPoint.X), Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(((MousePrevPoint.X + MouseCurrentPoint.X) / 2), ((MousePrevPoint.Y + MouseCurrentPoint.Y) / 2)) });
                                Vector.AddNewFigure(ellipse);
                                SelectedFigures.Add(ellipse);
                                pictureBox1.ContextMenuStrip = CopyDeleteMenu;
                            }
                            break;
                        }
                    case SettingsAndModes.EditorMode.Rectangle:
                        {
                            if (IsLeftMousePressed)
                            {
                                MouseCurrentPoint = new Point(e.X, e.Y);
                                pictureBox1.Invalidate();
                                VRectangle rect = new VRectangle(thicknessBar.Value / 100f, thickness, fill, new Point[] { new Point(Math.Min(MousePrevPoint.X, MouseCurrentPoint.X), Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(Math.Max(MousePrevPoint.X, MouseCurrentPoint.X), Math.Max(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(Math.Min(MousePrevPoint.X, MouseCurrentPoint.X), Math.Max(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(Math.Max(MousePrevPoint.X, MouseCurrentPoint.X), Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y)),
                                    new Point(((MousePrevPoint.X + MouseCurrentPoint.X) / 2), ((MousePrevPoint.Y + MouseCurrentPoint.Y) / 2)) });
                                Vector.AddNewFigure(rect);
                                SelectedFigures.Add(rect);
                                pictureBox1.ContextMenuStrip = CopyDeleteMenu;
                            }
                            break;
                        }
                }
                IsLeftMousePressed = false; //Мы отжали левую клавишу мышки
            }
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            foreach (GraphObject figure in Vector.GetAllFigures()) //Перебираем все созданные фигуры
            {
                figure.Draw(g); //Отрисовка фигуры
            }
            if (SelectedFigures.Count == 1) //Если у нас одна фигура
            {
                SelectedFigures[0].Select(g);
                SelectedFigures[0].DrawSelectArea(g);
            }
            else
            {
                foreach (GraphObject figure in SelectedFigures) //Перебираем все выбранные фигуры
                {

                    figure.Select(g);
                    Point min = new Point(Int32.MaxValue, Int32.MaxValue), max = new Point();
                    for (int i = 0; i < SelectAreaPoints.Length; i++)
                    {
                        if (SelectAreaPoints[i].X < min.X) min.X = SelectAreaPoints[i].X;
                        if (SelectAreaPoints[i].Y < min.Y) min.Y = SelectAreaPoints[i].Y;
                        if (SelectAreaPoints[i].X > max.X) max.X = SelectAreaPoints[i].X; //Если у данной точки X больше, назначаем в переменную
                        if (SelectAreaPoints[i].Y > max.Y) max.Y = SelectAreaPoints[i].Y;
                    }
                    g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), min.X, min.Y, max.X - min.X, max.Y - min.Y);

                    for (int i = 0; i < SelectAreaPoints.Length; i++)
                    {
                        g.FillRectangle(new SolidBrush(Color.White), SelectAreaPoints[i].X - 2, SelectAreaPoints[i].Y - 2, 5, 5);
                        g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), SelectAreaPoints[i].X - 2, SelectAreaPoints[i].Y - 2, 5, 5);
                    }
                }
            }

            if (IsLeftMousePressed)
            {
                switch (SettingsAndModes.Mode)
                {
                    case SettingsAndModes.EditorMode.Line:
                        {
                            g.DrawLine(new Pen(SettingsAndModes.EditLineColor, thicknessBar.Value / 100f), MousePrevPoint, MouseCurrentPoint);
                            break;
                        }
                    case SettingsAndModes.EditorMode.Circle:
                        {
                            g.DrawEllipse(new Pen(SettingsAndModes.EditLineColor, thicknessBar.Value / 100f), Math.Min(MousePrevPoint.X, MouseCurrentPoint.X), Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y),
                                Math.Abs(MousePrevPoint.X - MouseCurrentPoint.X), Math.Abs(MousePrevPoint.Y - MouseCurrentPoint.Y));
                            break;
                        }
                    case SettingsAndModes.EditorMode.Rectangle: //Мод построения прямоугольника
                        {
                            g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, thicknessBar.Value / 100f), Math.Min(MousePrevPoint.X, MouseCurrentPoint.X), Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y),
                                Math.Abs(MousePrevPoint.X - MouseCurrentPoint.X), Math.Abs(MousePrevPoint.Y - MouseCurrentPoint.Y));
                            break;
                        }
                    case SettingsAndModes.EditorMode.Cursor: //Мод курсора
                        {
                            switch (SettingsAndModes.CMode)
                            {
                                case SettingsAndModes.CursorMode.Select:
                                    {
                                        if (SelectPoint != null || SelectedAreaPoint != null) return; //Если мы выбирали точку, не рисуем
                                        g.DrawRectangle(new Pen(SettingsAndModes.EditLineColor, 1), Math.Min(MousePrevPoint.X, MouseCurrentPoint.X), Math.Min(MousePrevPoint.Y, MouseCurrentPoint.Y),
                                            Math.Abs(MousePrevPoint.X - MouseCurrentPoint.X), Math.Abs(MousePrevPoint.Y - MouseCurrentPoint.Y));
                                        break;
                                    }
                            }
                            break;
                        }
                }
            }
        }

        private void colorButton1_Click(object sender, EventArgs e)
        {
            ColorDialog MyDialog = new ColorDialog(); //Диалоговое окно выбора цвета
            MyDialog.AllowFullOpen = true; //Разрешаем определять любой цвет
            MyDialog.ShowHelp = false;
            MyDialog.Color = fill; //Какой цвет записан в переменную fill, такой назначаем в диалоговом окне

            if (MyDialog.ShowDialog() == DialogResult.OK) //Выбрали цвет и нажали ок
            {
                //Назначаем цвет
                fill = MyDialog.Color;
                colorButton1.BackColor = fill;
                if (SelectedFigures.Count != 0)
                {
                    foreach (GraphObject figure in SelectedFigures)
                    {
                        if (!(figure is Figure)) continue; //Наш векторный объект не является фигурой, значит ему нельзя назначить заливку
                        ((Figure)figure).Color = fill;
                    }
                    pictureBox1.Invalidate();
                }
            }
        }

        private void colorButton2_Click(object sender, EventArgs e)
        {
            ColorDialog MyDialog = new ColorDialog(); //Диалоговое окно выбора цвета
            MyDialog.AllowFullOpen = true; //Разрешаем определять любой цвет
            MyDialog.ShowHelp = false;
            MyDialog.Color = thickness; //Какой цвет записан в переменную thickness, такой назначаем в диалоговом окне

            if (MyDialog.ShowDialog() == DialogResult.OK) //Выбрали цвет и нажали ок
            {
                //Назначаем цвет
                thickness = MyDialog.Color;
                colorButton2.BackColor = thickness; //Назначаем цвет
                if (SelectedFigures.Count != 0)
                {
                    foreach (GraphObject figure in SelectedFigures)
                    {
                        figure.ThicknessColor = thickness; //Меняем цвет контура у выбранных объектов
                    }
                    pictureBox1.Invalidate();
                }
            }
        }

        private void buttonCursor_Click(object sender, EventArgs e)
        {
            SettingsAndModes.Mode = SettingsAndModes.EditorMode.Cursor; //Включаем Курсор мод
            pictureBox1.Invalidate();
            if (pictureBox1.ContextMenuStrip == null) pictureBox1.ContextMenuStrip = PasteMenu;
        }

        private void buttonLine_Click(object sender, EventArgs e)
        {
            SettingsAndModes.Mode = SettingsAndModes.EditorMode.Line;                                                                 
            pictureBox1.Invalidate();
            if (pictureBox1.ContextMenuStrip == null) pictureBox1.ContextMenuStrip = PasteMenu; //Назначаем меню вставки если оно было убрано
        }

        private void buttonRectangle_Click(object sender, EventArgs e)
        {
            SettingsAndModes.Mode = SettingsAndModes.EditorMode.Rectangle; //Включаем мод прямоугольников
            pictureBox1.Invalidate();
            if (pictureBox1.ContextMenuStrip == null) pictureBox1.ContextMenuStrip = PasteMenu; //Назначаем меню вставки если оно было убрано
        }

        private void buttonCircle_Click(object sender, EventArgs e)
        {
            SettingsAndModes.Mode = SettingsAndModes.EditorMode.Circle; //Включаем мод окружности                                                                 
            pictureBox1.Invalidate();
            if (pictureBox1.ContextMenuStrip == null) pictureBox1.ContextMenuStrip = PasteMenu;
        }

        private void thicknessBar_Scroll(object sender, EventArgs e)
        {
            if (SelectedFigures.Count != 0)
            {
                foreach (GraphObject figure in SelectedFigures)
                {
                    figure.Thickness = thicknessBar.Value / 100f; //Меняем толщину обводки у выбранных объектов
                }
                pictureBox1.Invalidate();
            }
        }

        private void Delete_Click(object sender, EventArgs e)
        {
            if (SelectedFigures.Count == 0) return; //У нас не выбраны объекты
            foreach (GraphObject vobject in SelectedFigures)
            {
                vobject.Remove();
                CopiedFigures.Remove(vobject); //Удаление из скопированных объектов
            }
            SelectedFigures.Clear(); //Удаление выбранных объектов
            pictureBox1.Invalidate();
        }

        private void Copy_Click(object sender, EventArgs e)
        {
            if (SelectedFigures.Count == 0) return; //У нас не выбраны объекты
            CopiedFigures.Clear(); //Очищаем список скопированных объектов
            CopiedFigures.AddRange(SelectedFigures); //Добавляем выбранные объекты в скопированные
        }

        private void Paste_Click(object sender, EventArgs e)
        {
            if (CopiedFigures.Count == 0) return; //У нас нет скопированных объектов
            SelectedFigures.Clear(); //Удаление выбранных объектов
            MyPoint? center = Vector.FindPbyID(CopiedFigures[0].GetPointsIDs()[CopiedFigures[0].GetPointsIDs().Length - 1]); //Ищем центр 1 объекта 
            int dx = MouseCurrentPoint.X - center.Value.X;
            int dy = MouseCurrentPoint.Y - center.Value.Y; //смещение по y
            Point min = new Point(Int32.MaxValue, Int32.MaxValue);
            Point max = new Point();

            foreach (GraphObject vobject in CopiedFigures) //Перебираем скопированные объекты
            {
                GraphObject clone = vobject.Clone(dx, dy); //Клонируем, передается смещение по x и y
                if (clone == null) return;
                Vector.AddNewFigure(clone); //Добавляем объект в список объектов
                SelectedFigures.Add(clone); //Автоматически выбираем скопированный объект
                foreach (int ID in clone.GetPointsIDs())
                {
                    MyPoint? point = Vector.FindPbyID(ID);
                    if (!point.HasValue) continue;
                    //Ищем максимальную позицию и минимальную
                    if (point.Value.X < min.X) min.X = point.Value.X;
                    if (point.Value.Y < min.Y) min.Y = point.Value.Y;
                    if (point.Value.X > max.X) max.X = point.Value.X; //Если у данной точки X больше, назначаем в переменную
                    if (point.Value.Y > max.Y) max.Y = point.Value.Y;
                }


            }
            SelectAreaPoints = new Point[] { min, max, new Point(min.X, max.Y), new Point(max.X, min.Y) };
            pictureBox1.Invalidate();
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete)
                    {
                        if (SelectedFigures.Count == 0) return; //У нас не выбраны объекты
                        foreach (GraphObject vobject in SelectedFigures)
                        {
                            vobject.Remove(); //Удаление фигуры вместе с точками
                            CopiedFigures.Remove(vobject); //Удаление из скопированных объектов
                        }
                        SelectedFigures.Clear(); //Удаление выбранных объектов
                        pictureBox1.Invalidate();
                    }
            if (e.KeyCode == Keys.V && e.Control)
            {
                        if (CopiedFigures.Count == 0) return; //У нас нет скопированных объектов
                        SelectedFigures.Clear(); //Удаление выбранных объектов
                        MyPoint? center = Vector.FindPbyID(CopiedFigures[0].GetPointsIDs()[CopiedFigures[0].GetPointsIDs().Length - 1]); //Ищем центр 1 объекта 
                        int dx = MouseCurrentPoint.X - center.Value.X;
                        int dy = MouseCurrentPoint.Y - center.Value.Y; //смещение по y                 
                        Point min = new Point(Int32.MaxValue, Int32.MaxValue);
                        Point max = new Point();

                        foreach (GraphObject vobject in CopiedFigures) //Перебираем скопированные объекты
                        {
                            GraphObject clone = vobject.Clone(dx, dy); //Клонируем, передается смещение по x и y
                            if (clone == null) return;
                            Vector.AddNewFigure(clone); //Добавляем объект в список объектов
                            SelectedFigures.Add(clone); //Автоматически выбираем скопированный объект
                            foreach (int ID in clone.GetPointsIDs())
                            {
                                MyPoint? point = Vector.FindPbyID(ID);
                                if (!point.HasValue) continue;
                                //Ищем максимальную позицию и минимальную
                                if (point.Value.X < min.X) min.X = point.Value.X;
                                if (point.Value.Y < min.Y) min.Y = point.Value.Y;
                                if (point.Value.X > max.X) max.X = point.Value.X; //Если у данной точки X больше, назначаем в переменную
                                if (point.Value.Y > max.Y) max.Y = point.Value.Y;
                            }
                        }
                        SelectAreaPoints = new Point[] { min, max, new Point(min.X, max.Y), new Point(max.X, min.Y) };
                        pictureBox1.Invalidate();
                    }
            if (e.KeyCode == Keys.C && e.Control)
            {
                        if (!e.Control) return;
                        if (SelectedFigures.Count == 0) return; //У нас не выбраны объекты
                        CopiedFigures.Clear(); //Очищаем список скопированных объектов
                        CopiedFigures.AddRange(SelectedFigures);
                    }
        }

        private void Open_Click(object sender, EventArgs e)
        {
            using (var openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "PNG Image|*.png";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    using (var stream = File.OpenRead(openFileDialog.FileName))
                    {
                        var bitmap = new Bitmap(stream);
                        pictureBox1.Image = bitmap;
                    }
                }
            }
        }

        private void Save_Click(object sender, EventArgs e)
        {
            using (var saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "PNG Image|*.png";
                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    using (var bitmap = new Bitmap(pictureBox1.Width, pictureBox1.Height))
                    {
                        pictureBox1.DrawToBitmap(bitmap, pictureBox1.ClientRectangle);
                        bitmap.Save(saveFileDialog.FileName, ImageFormat.Png);
                    }
                }
            }
        }
    }
}
