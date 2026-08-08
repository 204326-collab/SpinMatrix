namespace ImageLabApp.Core;

public static class Kernels
{
    #region Metodos
    //******************************************************************
    //************************** begin region **************************
    //**************************** Metodos *****************************
    //******************************************************************

    public static double[,] Average(int size)
    {
        var k = new double[size, size];
        double v = 1.0 / (size * size);
        for (int i = 0; i < size; i++)
            for (int j = 0; j < size; j++)
                k[i, j] = v;
        return k;
    }

    public static double[,] Gaussian(int size, double sigma)
    {
        if (size % 2 == 0) size++;
        var k = new double[size, size];
        int c = size / 2;
        double sum = 0;
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                double d2 = Math.Pow(i - c, 2) + Math.Pow(j - c, 2);
                k[i, j] = Math.Exp(-d2 / (2 * sigma * sigma));
                sum += k[i, j];
            }
        }
        for (int i = 0; i < size; i++)
            for (int j = 0; j < size; j++)
                k[i, j] /= sum;
        return k;
    }

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion

    #region Propiedades
    //******************************************************************
    //************************** begin region **************************
    //************************** Propiedades ***************************
    //******************************************************************

    public static double[,] Sharpen => new double[,] { { 0, -1, 0 }, { -1, 5, -1 }, { 0, -1, 0 } };

    public static double[,] SobelX => new double[,] { { -1, 0, 1 }, { -2, 0, 2 }, { -1, 0, 1 } };

    public static double[,] SobelY => new double[,] { { -1, -2, -1 }, { 0, 0, 0 }, { 1, 2, 1 } };

    public static double[,] PrewittX => new double[,] { { -1, 0, 1 }, { -1, 0, 1 }, { -1, 0, 1 } };

    public static double[,] PrewittY => new double[,] { { -1, -1, -1 }, { 0, 0, 0 }, { 1, 1, 1 } };

    public static double[,] Laplacian => new double[,] { { 0, 1, 0 }, { 1, -4, 1 }, { 0, 1, 0 } };

    public static double[,] AsymmetricDemo => new double[,] { { 0, 0, 0 }, { -1, 0, 1 }, { 0, 0, 0 } };

    //******************************************************************
    //*************************** end region ***************************
    //******************************************************************
    #endregion
}
